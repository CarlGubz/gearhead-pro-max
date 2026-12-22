// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using GearheadMechPro.Accounts;
using GearheadMechPro.Properties;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GearheadMechPro.Forms
{
    // The window that opens Gearhead Mech Pro: sign in and create an account in one modal, with tabs.
    //
    // At start it takes the place of the splash: it is shown on a thread of its own while the main form is built beneath
    // it, and its brand panel shows the progress of the start. It closes once the application is ready AND an account
    // is signed in - whichever comes last. An account kept signed in at the last start is signed in again by itself, so
    // that start looks as the splash did. Closing the window without signing in ends the application.
    //
    // After Sign Out the same window is shown as an ordinary modal dialog of the main form.
    public sealed class FrmSignIn : Form
    {
        // Variables
        private enum View { SignIn, SignUp, Welcome }
        //
        private const int BrandWidth = 380;
        private const int FormWidth = 880;
        private const int FormHeight = 640;
        private const int ContentLeft = 66;
        private const int ContentWidth = 368;
        //
        private readonly TaskCompletionSource<AccountInfo> _completion =
            new TaskCompletionSource<AccountInfo>(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _applicationReady;
        private volatile bool _readyRequested;
        private volatile bool _closeRequested;
        private AccountInfo _account;          // signed in, waiting for the application to be ready
        private bool _busy;
        private View _view;
        private bool _topMostWhileApplicationIsInForeground;
        // Controls
        private AuthBrandPanel _brand;
        private Panel _content;
        private AuthCloseButton _close;
        private Label _title;
        private Label _subtitle;
        private AuthSegmented _tabs;
        private Panel _signInPanel;
        private Panel _signUpPanel;
        private Panel _welcomePanel;
        private Label _notice;
        // Sign in
        private AuthTextField _signInEmail;
        private AuthTextField _signInPassword;
        private AuthCheckBox _signInKeep;
        private Label _signInError;
        private AuthButton _signInButton;
        // Sign up
        private AuthTextField _signUpName;
        private AuthTextField _signUpEmail;
        private AuthTextField _signUpPassword;
        private AuthStrengthMeter _signUpStrength;
        private Label _signUpHint;
        private AuthTextField _signUpConfirm;
        private AuthCheckBox _signUpKeep;
        private Label _signUpError;
        private AuthButton _signUpButton;
        // Welcome
        private AuthAvatar _avatar;
        private Label _welcomeName;
        private Label _welcomeEmail;
        private Label _welcomeStatus;
        private AuthLink _welcomeSwitch;


        // Properties
        // Completed with the signed in account once the window may close, or with null when it was closed without one
        public Task<AccountInfo> Completion { get { return _completion.Task; } }
        public AccountInfo Result { get; private set; }
        // The startup window stays above the main form, which is shown beneath it on another thread, but it must not stay
        // above an application the user has switched to meanwhile
        public bool TopMostWhileApplicationIsInForeground
        {
            get { return _topMostWhileApplicationIsInForeground; }
            set { _topMostWhileApplicationIsInForeground = value; }
        }


        // Constructors
        // applicationReady: false while the main form is still being built, see NotifyApplicationReady
        public FrmSignIn(bool applicationReady)
        {
            _applicationReady = applicationReady;
            //
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(FormWidth, FormHeight);
            BackColor = AuthStyle.Surface;
            Font = new Font(AuthStyle.FontName, 9.75f);
            Text = Globals.ProductName + " - Sign in";
            ShowInTaskbar = true;
            DoubleBuffered = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath);
            }
            catch (Exception) { }
            //
            BuildBrand();
            BuildContent();
            ResumeLayout(false);
            //
            _brand.Loading = !applicationReady;
            _brand.Status = applicationReady ? "Ready" : "Loading " + Globals.ProductName + "…";
            // Start with the account kept signed in, else with the sign in, or with the sign up when there is no account
            AccountInfo remembered = null;
            string lastEmail = null;
            bool hasAccounts = false;
            try
            {
                remembered = LocalAccountStore.GetRememberedAccount();
                lastEmail = LocalAccountStore.GetLastUsedEmail();
                hasAccounts = LocalAccountStore.HasAccounts;
                if (LocalAccountStore.LastReadWarning != null) ShowNotice(LocalAccountStore.LastReadWarning);
            }
            catch (Exception ex)
            {
                ShowNotice("The accounts could not be read: " + ex.Message);
            }
            //
            if (lastEmail != null) _signInEmail.Text = lastEmail;
            if (remembered != null) ShowWelcome(remembered, true);
            else ShowView(hasAccounts ? View.SignIn : View.SignUp);
        }
        // Shows the window on a thread of its own, so that it is drawn and answers while the main form is built
        public static FrmSignIn StartOnOwnThread()
        {
            FrmSignIn form = null;
            Exception error = null;
            using (ManualResetEventSlim created = new ManualResetEventSlim())
            {
                Thread thread = new Thread(() =>
                {
                    try
                    {
                        form = new FrmSignIn(false) { TopMostWhileApplicationIsInForeground = true };
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                    finally
                    {
                        created.Set();
                    }
                    if (form != null) Application.Run(form);
                });
                thread.Name = "Sign in";
                thread.IsBackground = true;
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                created.Wait();
            }
            if (error != null) throw new InvalidOperationException("The sign in window could not be created.", error);
            return form;
        }


        // Thread safe methods
        // The main form is ready: the window closes as soon as an account is signed in
        public void NotifyApplicationReady()
        {
            _readyRequested = true;
            RunOnFormThread(ApplyApplicationReady);
        }
        public void BringToFrontThreadSafe()
        {
            RunOnFormThread(() =>
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Activate();
                FocusFirstField();
            });
        }
        // Closes the window without an account, as when the start failed
        public void CloseThreadSafe()
        {
            _closeRequested = true;
            RunOnFormThread(Close);
        }
        private void RunOnFormThread(Action action)
        {
            try
            {
                if (IsHandleCreated && !IsDisposed) BeginInvoke(action);
                // Otherwise the request is taken up in OnShown
            }
            catch (InvalidOperationException) { }   // closed meanwhile; ObjectDisposedException is one too
        }


        // Building
        private void BuildBrand()
        {
            Image artwork = null;
            Image logo = null;
            try { artwork = Resources.Splash_01; } catch (Exception) { }
            try
            {
                if (Icon != null) using (Icon icon = new Icon(Icon, 32, 32)) logo = icon.ToBitmap();
            }
            catch (Exception) { }
            _brand = new AuthBrandPanel(artwork, logo)
            {
                Bounds = new Rectangle(0, 0, BrandWidth, FormHeight),
                Product = Globals.ProductName,
                Version = Globals.VersionText.Trim(),
            };
            _brand.MouseDown += DragWindow_MouseDown;
            Controls.Add(_brand);
        }
        private void BuildContent()
        {
            _content = new Panel
            {
                Bounds = new Rectangle(BrandWidth, 0, FormWidth - BrandWidth, FormHeight),
                BackColor = AuthStyle.Surface,
            };
            _content.MouseDown += DragWindow_MouseDown;
            Controls.Add(_content);
            //
            _close = new AuthCloseButton { Location = new Point(_content.Width - 44, 12), TabStop = false };
            _close.Click += (s, e) => Close();
            new ToolTip().SetToolTip(_close, "Exit " + Globals.ProductName);
            _content.Controls.Add(_close);
            //
            _title = NewLabel(new Rectangle(ContentLeft, 54, ContentWidth, 40), AuthStyle.FontNameSemibold, 20f, AuthStyle.Text);
            _subtitle = NewLabel(new Rectangle(ContentLeft, 96, ContentWidth, 22), AuthStyle.FontName, 10f, AuthStyle.TextDim);
            _content.Controls.Add(_title);
            _content.Controls.Add(_subtitle);
            //
            _tabs = new AuthSegmented
            {
                Bounds = new Rectangle(ContentLeft, 134, ContentWidth, 40),
                Items = new[] { "Sign in", "Create account" },
                TabIndex = 0,
            };
            _tabs.SelectedIndexChanged += (s, e) => ShowView(_tabs.SelectedIndex == 0 ? View.SignIn : View.SignUp);
            _content.Controls.Add(_tabs);
            //
            _notice = NewLabel(new Rectangle(ContentLeft, FormHeight - 34, ContentWidth, 22), AuthStyle.FontName, 8.25f, AuthStyle.TextDim);
            _notice.TextAlign = ContentAlignment.MiddleCenter;
            _notice.Text = AccountService.IsRemoteConfigured
                         ? "Online accounts. When the account server cannot be reached, you sign in offline."
                         : "Accounts are kept on this computer for this Windows user.";
            _content.Controls.Add(_notice);
            //
            BuildSignIn();
            BuildSignUp();
            BuildWelcome();
        }
        private void BuildSignIn()
        {
            _signInPanel = NewViewPanel(new Rectangle(ContentLeft, 190, ContentWidth, 400));
            int y = 0;
            _signInPanel.Controls.Add(NewFieldLabel("Email", y));
            _signInEmail = NewField(y + 22, "name@company.com", false, 1);
            _signInEmail.EnterPressed += (s, e) => _signInPassword.Focus();
            _signInPanel.Controls.Add(_signInEmail);
            y += 76;
            _signInPanel.Controls.Add(NewFieldLabel("Password", y));
            _signInPassword = NewField(y + 22, "Your password", true, 2);
            _signInPassword.EnterPressed += (s, e) => SubmitSignIn();
            _signInPanel.Controls.Add(_signInPassword);
            y += 78;
            _signInKeep = new AuthCheckBox
            {
                Bounds = new Rectangle(0, y, 200, 22),
                Text = "Keep me signed in",
                Checked = true,
                TabIndex = 3,
            };
            _signInPanel.Controls.Add(_signInKeep);
            y += 30;
            _signInError = NewErrorLabel(y);
            _signInPanel.Controls.Add(_signInError);
            y += 44;
            _signInButton = new AuthButton { Bounds = new Rectangle(0, y, ContentWidth, 46), Text = "Sign in", TabIndex = 4 };
            _signInButton.Click += (s, e) => SubmitSignIn();
            _signInPanel.Controls.Add(_signInButton);
            y += 66;
            _signInPanel.Controls.Add(NewSwitchLine(y, "New to " + Globals.ProductName + "?", "Create an account", View.SignUp, 5));
            _signInEmail.TextChanged += (s, e) => ClearError(_signInEmail, _signInError);
            _signInPassword.TextChanged += (s, e) => ClearError(_signInPassword, _signInError);
            _content.Controls.Add(_signInPanel);
        }
        private void BuildSignUp()
        {
            _signUpPanel = NewViewPanel(new Rectangle(ContentLeft, 190, ContentWidth, 410));
            int y = 0;
            _signUpPanel.Controls.Add(NewFieldLabel("Full name", y));
            _signUpName = NewField(y + 20, "Jane Engineer", false, 1);
            _signUpName.MaxLength = 100;
            _signUpName.EnterPressed += (s, e) => _signUpEmail.Focus();
            _signUpPanel.Controls.Add(_signUpName);
            y += 68;
            _signUpPanel.Controls.Add(NewFieldLabel("Email", y));
            _signUpEmail = NewField(y + 20, "name@company.com", false, 2);
            _signUpEmail.MaxLength = 254;
            _signUpEmail.EnterPressed += (s, e) => _signUpPassword.Focus();
            _signUpPanel.Controls.Add(_signUpEmail);
            y += 68;
            _signUpPanel.Controls.Add(NewFieldLabel("Password", y));
            _signUpPassword = NewField(y + 20, "At least " + LocalAccountStore.MinPasswordLength + " characters", true, 3);
            _signUpPassword.EnterPressed += (s, e) => _signUpConfirm.Focus();
            _signUpPanel.Controls.Add(_signUpPassword);
            _signUpStrength = new AuthStrengthMeter { Bounds = new Rectangle(0, y + 72, 150, 5) };
            _signUpPanel.Controls.Add(_signUpStrength);
            _signUpHint = NewLabel(new Rectangle(158, y + 66, ContentWidth - 158, 18), AuthStyle.FontName, 8.25f, AuthStyle.TextDim);
            _signUpHint.TextAlign = ContentAlignment.MiddleRight;
            _signUpHint.Text = "Use letters and numbers";
            _signUpPanel.Controls.Add(_signUpHint);
            y += 90;
            _signUpPanel.Controls.Add(NewFieldLabel("Confirm password", y));
            _signUpConfirm = NewField(y + 20, "Repeat the password", true, 4);
            _signUpConfirm.EnterPressed += (s, e) => SubmitSignUp();
            _signUpPanel.Controls.Add(_signUpConfirm);
            y += 70;
            _signUpKeep = new AuthCheckBox
            {
                Bounds = new Rectangle(0, y, 200, 22),
                Text = "Keep me signed in",
                Checked = true,
                TabIndex = 5,
            };
            _signUpPanel.Controls.Add(_signUpKeep);
            y += 24;
            _signUpError = NewErrorLabel(y);
            _signUpError.Height = 34;
            _signUpPanel.Controls.Add(_signUpError);
            y += 36;
            _signUpButton = new AuthButton { Bounds = new Rectangle(0, y, ContentWidth, 46), Text = "Create account", TabIndex = 6 };
            _signUpButton.Click += (s, e) => SubmitSignUp();
            _signUpPanel.Controls.Add(_signUpButton);
            //
            _signUpName.TextChanged += (s, e) => ClearError(_signUpName, _signUpError);
            _signUpEmail.TextChanged += (s, e) => ClearError(_signUpEmail, _signUpError);
            _signUpPassword.TextChanged += (s, e) =>
            {
                ClearError(_signUpPassword, _signUpError);
                int strength = LocalAccountStore.GetPasswordStrength(_signUpPassword.Text);
                _signUpStrength.Strength = strength;
                _signUpHint.Text = strength == 0 ? "Use letters and numbers"
                                 : LocalAccountStore.ValidatePassword(_signUpPassword.Text) ?? AuthStrengthMeter.Describe(strength);
            };
            _signUpConfirm.TextChanged += (s, e) => ClearError(_signUpConfirm, _signUpError);
            _content.Controls.Add(_signUpPanel);
        }
        private void BuildWelcome()
        {
            _welcomePanel = NewViewPanel(new Rectangle(ContentLeft, 150, ContentWidth, 360));
            _avatar = new AuthAvatar { Bounds = new Rectangle((ContentWidth - 96) / 2, 10, 96, 96) };
            _welcomePanel.Controls.Add(_avatar);
            _welcomeName = NewLabel(new Rectangle(0, 120, ContentWidth, 30), AuthStyle.FontNameSemibold, 14f, AuthStyle.Text);
            _welcomeName.TextAlign = ContentAlignment.MiddleCenter;
            _welcomePanel.Controls.Add(_welcomeName);
            _welcomeEmail = NewLabel(new Rectangle(0, 152, ContentWidth, 22), AuthStyle.FontName, 10f, AuthStyle.TextDim);
            _welcomeEmail.TextAlign = ContentAlignment.MiddleCenter;
            _welcomePanel.Controls.Add(_welcomeEmail);
            //
            Panel status = new Panel { Bounds = new Rectangle(0, 196, ContentWidth, 48), BackColor = AuthStyle.Surface };
            status.Paint += (s, e) =>
            {
                AuthStyle.Smooth(e.Graphics);
                using (System.Drawing.Drawing2D.GraphicsPath path =
                       AuthStyle.RoundedRectangle(new RectangleF(0.5f, 0.5f, status.Width - 1.5f, status.Height - 1.5f), 10))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(240, 248, 249)))
                using (Pen pen = new Pen(AuthStyle.AccentSoft))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            };
            _welcomeStatus = new Label
            {
                Bounds = new Rectangle(1, 1, ContentWidth - 2, 46),
                Font = new Font(AuthStyle.FontName, 10f),
                ForeColor = AuthStyle.AccentPressed,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
            };
            status.Controls.Add(_welcomeStatus);
            _welcomePanel.Controls.Add(status);
            //
            _welcomeSwitch = new AuthLink { Text = "Use a different account", TabIndex = 1 };
            _welcomeSwitch.Location = new Point((ContentWidth - _welcomeSwitch.PreferredWidth) / 2, 266);
            _welcomeSwitch.Click += (s, e) => UseDifferentAccount();
            _welcomePanel.Controls.Add(_welcomeSwitch);
            _content.Controls.Add(_welcomePanel);
        }
        private static Label NewLabel(Rectangle bounds, string fontName, float size, Color color)
        {
            return new Label
            {
                Bounds = bounds,
                Font = new Font(fontName, size),
                ForeColor = color,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                AutoEllipsis = true,
            };
        }
        private static Label NewFieldLabel(string text, int y)
        {
            Label label = NewLabel(new Rectangle(0, y, ContentWidth, 20), AuthStyle.FontNameSemibold, 9.25f, AuthStyle.Text);
            label.Text = text;
            return label;
        }
        private static Label NewErrorLabel(int y)
        {
            Label label = NewLabel(new Rectangle(0, y, ContentWidth, 38), AuthStyle.FontName, 9.25f, AuthStyle.Error);
            label.AutoEllipsis = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }
        private static AuthTextField NewField(int y, string placeholder, bool password, int tabIndex)
        {
            return new AuthTextField
            {
                Bounds = new Rectangle(0, y, ContentWidth, 42),
                Placeholder = placeholder,
                IsPassword = password,
                TabIndex = tabIndex,
            };
        }
        private Panel NewViewPanel(Rectangle bounds)
        {
            Panel panel = new Panel { Bounds = bounds, BackColor = AuthStyle.Surface, Visible = false, TabIndex = 1 };
            panel.MouseDown += DragWindow_MouseDown;
            return panel;
        }
        private Control NewSwitchLine(int y, string question, string action, View view, int tabIndex)
        {
            Panel line = new Panel { Bounds = new Rectangle(0, y, ContentWidth, 24), BackColor = AuthStyle.Surface };
            Label text = new Label
            {
                AutoSize = true,
                Text = question,
                Font = new Font(AuthStyle.FontName, 9.75f),
                ForeColor = AuthStyle.TextDim,
                BackColor = Color.Transparent,
                UseMnemonic = false,
            };
            AuthLink link = new AuthLink { Text = action, TabIndex = tabIndex };
            int width = text.PreferredWidth + 2 + link.PreferredWidth;
            text.Location = new Point((ContentWidth - width) / 2, 2);
            link.Location = new Point(text.Location.X + text.PreferredWidth + 2, 2);
            link.Click += (s, e) => _tabs.SelectedIndex = view == View.SignIn ? 0 : 1;
            line.Controls.Add(text);
            line.Controls.Add(link);
            return line;
        }


        // Views
        private void ShowView(View view)
        {
            _view = view;
            _tabs.Visible = view != View.Welcome;
            _signInPanel.Visible = view == View.SignIn;
            _signUpPanel.Visible = view == View.SignUp;
            _welcomePanel.Visible = view == View.Welcome;
            if (view == View.SignIn)
            {
                _tabs.SelectedIndex = 0;
                _title.Text = "Welcome back";
                _subtitle.Text = "Sign in to continue to " + Globals.ProductName + ".";
            }
            else if (view == View.SignUp)
            {
                _tabs.SelectedIndex = 1;
                _title.Text = "Create your account";
                _subtitle.Text = "It takes less than a minute to get started.";
            }
            if (IsHandleCreated) FocusFirstField();
        }
        private void FocusFirstField()
        {
            if (_view == View.SignIn)
            {
                if (_signInEmail.Text.Length > 0) _signInPassword.Focus();
                else _signInEmail.Focus();
            }
            else if (_view == View.SignUp) _signUpName.Focus();
            else _welcomeSwitch.Focus();
        }
        // remembered: the account kept signed in at the last start, which the user may still swap for another one
        private void ShowWelcome(AccountInfo account, bool remembered)
        {
            _account = account;
            string firstName = (account.FullName ?? "").Split(' ')[0];
            _title.Text = firstName.Length > 0 ? "Welcome back, " + firstName : "Welcome back";
            _subtitle.Text = remembered ? "You are signed in on this computer." : "You are signed in.";
            _avatar.Initials = account.Initials;
            _welcomeName.Text = account.FullName;
            _welcomeEmail.Text = account.Email;
            _welcomeSwitch.Visible = remembered;
            _welcomeStatus.Text = account.IsOffline ? "Account server unreachable - signed in offline. Preparing your workspace…"
                                : _applicationReady ? "Opening your workspace…" : "Preparing your workspace…";
            ShowView(View.Welcome);
        }
        private void UseDifferentAccount()
        {
            try { LocalAccountStore.SignOut(); } catch (Exception) { }
            _account = null;
            ShowView(View.SignIn);
        }
        private void ShowNotice(string text)
        {
            _notice.ForeColor = AuthStyle.Error;
            _notice.Text = text;
        }


        // Submitting
        private async void SubmitSignIn()
        {
            if (_busy || _view != View.SignIn) return;
            ClearAllErrors();
            string email = _signInEmail.Text;
            string password = _signInPassword.Text;
            bool keep = _signInKeep.Checked;
            //
            SetBusy(_signInButton, true, "Signing in");
            AccountResult result;
            try
            {
                result = await AccountService.SignInAsync(email, password, keep);
            }
            catch (Exception ex)
            {
                result = AccountResult.Fail("The accounts could not be read: " + ex.Message);
            }
            if (IsDisposed) return;
            SetBusy(_signInButton, false, "Sign in");
            //
            if (!result.Success)
            {
                ShowError(_signInError, result.Error);
                AuthTextField field = result.Field == AccountField.Email ? _signInEmail : _signInPassword;
                field.HasError = true;
                field.SelectAllText();
                return;
            }
            _signInPassword.Text = "";
            Authenticated(result.Account);
        }
        private async void SubmitSignUp()
        {
            if (_busy || _view != View.SignUp) return;
            ClearAllErrors();
            string name = _signUpName.Text;
            string email = _signUpEmail.Text;
            string password = _signUpPassword.Text;
            bool keep = _signUpKeep.Checked;
            // What can be told at once is told before the password is hashed
            string error;
            if ((error = LocalAccountStore.ValidateFullName(name)) != null) { FieldError(_signUpName, error); return; }
            if ((error = LocalAccountStore.ValidateEmail(email)) != null) { FieldError(_signUpEmail, error); return; }
            if ((error = LocalAccountStore.ValidatePassword(password)) != null) { FieldError(_signUpPassword, error); return; }
            if (password != _signUpConfirm.Text) { FieldError(_signUpConfirm, "The passwords do not match."); return; }
            //
            SetBusy(_signUpButton, true, "Creating account");
            AccountResult result;
            try
            {
                result = await AccountService.SignUpAsync(name, email, password, keep);
            }
            catch (Exception ex)
            {
                result = AccountResult.Fail("The account could not be saved: " + ex.Message);
            }
            if (IsDisposed) return;
            SetBusy(_signUpButton, false, "Create account");
            //
            // Created on the account server, which wants the email confirmed before the first sign in
            if (result.IsInformation)
            {
                _signInEmail.Text = email.Trim();
                _signUpPassword.Text = "";
                _signUpConfirm.Text = "";
                ShowView(View.SignIn);
                ShowError(_signInError, result.Error, true);
                return;
            }
            if (!result.Success)
            {
                AuthTextField field = result.Field == AccountField.FullName ? _signUpName
                                    : result.Field == AccountField.Email ? _signUpEmail
                                    : result.Field == AccountField.Password ? _signUpPassword : null;
                if (field != null) FieldError(field, result.Error);
                else ShowError(_signUpError, result.Error);
                return;
            }
            _signUpPassword.Text = "";
            _signUpConfirm.Text = "";
            _signInEmail.Text = result.Account.Email;
            Authenticated(result.Account);
        }
        private void FieldError(AuthTextField field, string error)
        {
            field.HasError = true;
            ShowError(field.Parent == _signInPanel ? _signInError : _signUpError, error);
            field.SelectAllText();
        }
        private static void ShowError(Label label, string error, bool information = false)
        {
            label.ForeColor = information ? AuthStyle.AccentPressed : AuthStyle.Error;
            label.Text = error;
        }
        private static void ClearError(AuthTextField field, Label label)
        {
            if (!field.HasError && label.Text.Length == 0) return;
            field.HasError = false;
            label.Text = "";
        }
        private void ClearAllErrors()
        {
            foreach (AuthTextField field in new[] { _signInEmail, _signInPassword, _signUpName, _signUpEmail,
                                                    _signUpPassword, _signUpConfirm })
                field.HasError = false;
            _signInError.Text = "";
            _signUpError.Text = "";
        }
        private void SetBusy(AuthButton button, bool busy, string text)
        {
            _busy = busy;
            button.Busy = busy;
            button.Text = busy ? text + "…" : text;
            _tabs.Enabled = !busy;
        }


        // Completing
        private void Authenticated(AccountInfo account)
        {
            if (_applicationReady) Finish(account);
            else ShowWelcome(account, false);
        }
        private void ApplyApplicationReady()
        {
            if (_applicationReady || IsDisposed) return;
            _applicationReady = true;
            _brand.Loading = false;
            _brand.Status = "Ready";
            if (_view == View.Welcome && _account != null) Finish(_account);
        }
        private void Finish(AccountInfo account)
        {
            Result = account;
            _completion.TrySetResult(account);
            DialogResult = DialogResult.OK;
            Close();
        }


        // Window
        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams createParams = base.CreateParams;
                createParams.ClassStyle |= CS_DROPSHADOW;
                return createParams;
            }
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Rounded corners on Windows 11; ignored by earlier versions
            try
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
            catch (Exception) { }
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_closeRequested)
            {
                Close();
                return;
            }
            if (_readyRequested) ApplyApplicationReady();
            // An account kept signed in, shown when the application is already ready, needs no answer
            if (_applicationReady && _view == View.Welcome && _account != null && !_welcomeSwitch.Visible)
            {
                Finish(_account);
                return;
            }
            Activate();
            FocusFirstField();
        }
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (_topMostWhileApplicationIsInForeground) TopMost = true;
        }
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // The foreground window is known only after the activation change is completed
            if (_topMostWhileApplicationIsInForeground && IsHandleCreated) BeginInvoke((MethodInvoker)LeaveTopMost);
        }
        private void LeaveTopMost()
        {
            if (IsDisposed || !IsHandleCreated) return;
            IntPtr foregroundWindow = ForegroundWindowTools.GetForegroundWindowOfAnotherApplication();
            if (foregroundWindow == IntPtr.Zero) return;
            // Leaving the top most band places the window above all other windows, so it is moved behind the active one
            TopMost = false;
            ForegroundWindowTools.PlaceBehind(Handle, foregroundWindow);
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // A password is being checked: the window closes once the check is done, not in its middle
            if (_busy && !_closeRequested && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            // Closed without an account: the application ends
            _completion.TrySetResult(Result);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(AuthStyle.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
        private void DragWindow_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }


        // Native
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}
