// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GearheadMechPro.Accounts
{
    // The account a person signed in with
    public sealed class AccountInfo
    {
        public string Id { get; }
        public string FullName { get; }
        public string Email { get; }
        // The id of the account on the account server (Supabase); null for an account that exists on this computer only
        public string RemoteId { get; internal set; }
        // Signed in from the copy on this computer because the account server could not be reached
        public bool IsOffline { get; internal set; }
        // The session of the account server - kept in memory only, for later calls to it
        public string AccessToken { get; internal set; }
        public string RefreshToken { get; internal set; }
        public bool IsCloudAccount { get { return RemoteId != null; } }
        public string StatusText
        {
            get
            {
                if (RemoteId == null) return "Local account - this computer only";
                return IsOffline || AccessToken == null ? "Online account - signed in offline" : "Online account";
            }
        }
        public string Initials
        {
            get
            {
                string[] words = (FullName ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) return string.IsNullOrEmpty(Email) ? "?" : Email.Substring(0, 1).ToUpperInvariant();
                if (words.Length == 1) return words[0].Substring(0, 1).ToUpperInvariant();
                return (words[0].Substring(0, 1) + words[words.Length - 1].Substring(0, 1)).ToUpperInvariant();
            }
        }
        public AccountInfo(string id, string fullName, string email)
        {
            Id = id;
            FullName = fullName;
            Email = email;
        }
    }

    // The fields of a form an error belongs to
    public enum AccountField { None, FullName, Email, Password, ConfirmPassword }

    public sealed class AccountResult
    {
        public bool Success { get; private set; }
        public AccountInfo Account { get; private set; }
        public string Error { get; private set; }
        public AccountField Field { get; private set; }
        // Not an error but news, such as "confirm your email": shown in the accent color
        public bool IsInformation { get; private set; }
        public static AccountResult Information(string message)
        {
            return new AccountResult { Success = false, Error = message, IsInformation = true };
        }
        public static AccountResult Ok(AccountInfo account) { return new AccountResult { Success = true, Account = account }; }
        public static AccountResult Fail(string error, AccountField field = AccountField.None)
        {
            return new AccountResult { Success = false, Error = error, Field = field };
        }
    }

    // The account of this session
    public static class AccountSession
    {
        private static AccountInfo _current;
        public static event EventHandler Changed;
        public static AccountInfo Current
        {
            get { return _current; }
            set
            {
                _current = value;
                Changed?.Invoke(null, EventArgs.Empty);
            }
        }
    }

    // The accounts of the Windows user, kept on this computer.
    //
    // The accounts are written to %LOCALAPPDATA%\GearheadMechPro\accounts.json - per Windows user and outside the
    // application folder, so that a folder that is copied or zipped never takes them along. A password is never stored:
    // only a salted PBKDF2-SHA256 hash of it. "Keep me signed in" stores the id of the account, so the next start signs
    // it in without asking.
    //
    // The file is also the offline copy of the accounts of the account server (see AccountService): an account with a
    // RemoteId was signed in on Supabase at least once, and its hash is that of the last password Supabase accepted.
    public static class LocalAccountStore
    {
        // Variables
        private const int CurrentFileVersion = 1;
        private const int HashSize = 32;
        private const int SaltSize = 16;
        private const int Iterations = 600_000;          // OWASP recommendation for PBKDF2-HMAC-SHA256
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockoutTime = TimeSpan.FromSeconds(30);
        public const int MinPasswordLength = 8;
        //
        private static readonly object _lock = new object();
        private static readonly Dictionary<string, int> _failedAttempts = new Dictionary<string, int>();
        private static readonly Dictionary<string, DateTime> _lockedUntil = new Dictionary<string, DateTime>();
        private static readonly Regex _emailRegex =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };
        private static string _fileNameOverride;


        // Properties
        public static string FileName
        {
            get
            {
                if (_fileNameOverride != null) return _fileNameOverride;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "GearheadMechPro", "accounts.json");
            }
            // For tests
            set { _fileNameOverride = value; }
        }
        // Set when a damaged file was set aside at its last read
        public static string LastReadWarning { get; private set; }
        public static bool HasAccounts
        {
            get { lock (_lock) return Read().Accounts.Count > 0; }
        }


        // Methods
        public static string NormalizeEmail(string email)
        {
            return (email ?? "").Trim().ToLowerInvariant();
        }
        public static string ValidateFullName(string fullName)
        {
            fullName = (fullName ?? "").Trim();
            if (fullName.Length == 0) return "Enter your name.";
            if (fullName.Length > 100) return "The name is too long.";
            return null;
        }
        public static string ValidateEmail(string email)
        {
            email = (email ?? "").Trim();
            if (email.Length == 0) return "Enter your email address.";
            if (email.Length > 254 || !_emailRegex.IsMatch(email)) return "Enter a valid email address.";
            return null;
        }
        public static string ValidatePassword(string password)
        {
            password = password ?? "";
            if (password.Length < MinPasswordLength)
                return "Use at least " + MinPasswordLength + " characters.";
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                return "Use both letters and numbers.";
            return null;
        }
        // 0 = empty, 1 = weak, 2 = fair, 3 = good, 4 = strong
        public static int GetPasswordStrength(string password)
        {
            if (string.IsNullOrEmpty(password)) return 0;
            int score = 0;
            if (password.Length >= MinPasswordLength) score++;
            if (password.Length >= 12) score++;
            if (password.Any(char.IsUpper) && password.Any(char.IsLower)) score++;
            if (password.Any(char.IsDigit)) score++;
            if (password.Any(c => !char.IsLetterOrDigit(c))) score++;
            if (ValidatePassword(password) != null) return 1;
            return Math.Max(1, Math.Min(4, score - 1));
        }
        //
        public static AccountResult SignUp(string fullName, string email, string password, bool keepSignedIn)
        {
            string error;
            if ((error = ValidateFullName(fullName)) != null) return AccountResult.Fail(error, AccountField.FullName);
            if ((error = ValidateEmail(email)) != null) return AccountResult.Fail(error, AccountField.Email);
            if ((error = ValidatePassword(password)) != null) return AccountResult.Fail(error, AccountField.Password);
            //
            string normalizedEmail = NormalizeEmail(email);
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Hash(password, salt, Iterations);   // outside the lock: it takes a moment
            //
            lock (_lock)
            {
                AccountFile file = Read();
                if (file.Accounts.Any(a => a.Email == normalizedEmail))
                    return AccountResult.Fail("An account with this email already exists. Sign in instead.", AccountField.Email);
                //
                AccountRecord record = new AccountRecord
                {
                    Id = Guid.NewGuid().ToString("N"),
                    FullName = fullName.Trim(),
                    Email = normalizedEmail,
                    PasswordHash = Convert.ToBase64String(hash),
                    Salt = Convert.ToBase64String(salt),
                    Iterations = Iterations,
                    CreatedUtc = DateTime.UtcNow,
                    LastSignInUtc = DateTime.UtcNow,
                };
                file.Accounts.Add(record);
                file.RememberedAccountId = keepSignedIn ? record.Id : null;
                Write(file);
                return AccountResult.Ok(ToInfo(record));
            }
        }
        public static AccountResult SignIn(string email, string password, bool keepSignedIn)
        {
            if (string.IsNullOrWhiteSpace(email)) return AccountResult.Fail("Enter your email address.", AccountField.Email);
            if (string.IsNullOrEmpty(password)) return AccountResult.Fail("Enter your password.", AccountField.Password);
            //
            string normalizedEmail = NormalizeEmail(email);
            AccountRecord record;
            lock (_lock)
            {
                DateTime lockedUntil;
                if (_lockedUntil.TryGetValue(normalizedEmail, out lockedUntil) && lockedUntil > DateTime.UtcNow)
                {
                    int seconds = (int)Math.Ceiling((lockedUntil - DateTime.UtcNow).TotalSeconds);
                    return AccountResult.Fail("Too many attempts. Try again in " + seconds + " s.", AccountField.Password);
                }
                record = Read().Accounts.FirstOrDefault(a => a.Email == normalizedEmail);
            }
            // An unknown email costs as much time as a wrong password, so the time does not tell which one it was
            bool valid;
            if (record == null)
            {
                Hash(password, new byte[SaltSize], Iterations);
                valid = false;
            }
            else valid = Verify(password, record);
            //
            lock (_lock)
            {
                if (!valid)
                {
                    int count;
                    _failedAttempts.TryGetValue(normalizedEmail, out count);
                    count++;
                    if (count >= MaxFailedAttempts)
                    {
                        _lockedUntil[normalizedEmail] = DateTime.UtcNow + LockoutTime;
                        count = 0;
                    }
                    _failedAttempts[normalizedEmail] = count;
                    return AccountResult.Fail("The email or password is incorrect.", AccountField.Password);
                }
                _failedAttempts.Remove(normalizedEmail);
                _lockedUntil.Remove(normalizedEmail);
                //
                AccountFile file = Read();
                AccountRecord stored = file.Accounts.FirstOrDefault(a => a.Id == record.Id);
                if (stored == null) return AccountResult.Fail("The account no longer exists.", AccountField.Email);
                stored.LastSignInUtc = DateTime.UtcNow;
                file.RememberedAccountId = keepSignedIn ? stored.Id : null;
                TryWrite(file);
                return AccountResult.Ok(ToInfo(stored));
            }
        }
        // The account kept signed in at the last sign in, if any
        public static AccountInfo GetRememberedAccount()
        {
            lock (_lock)
            {
                AccountFile file = Read();
                if (string.IsNullOrEmpty(file.RememberedAccountId)) return null;
                AccountRecord record = file.Accounts.FirstOrDefault(a => a.Id == file.RememberedAccountId);
                return record != null ? ToInfo(record) : null;
            }
        }
        public static void SignOut()
        {
            lock (_lock)
            {
                AccountFile file = Read();
                if (file.RememberedAccountId == null) return;
                file.RememberedAccountId = null;
                TryWrite(file);
            }
        }
        // An account Supabase accepted: kept here, so that it can sign in while Supabase cannot be reached. The password
        // Supabase accepted becomes the local one
        public static AccountInfo SaveRemoteAccount(string remoteId, string fullName, string email, string password,
                                                    bool keepSignedIn)
        {
            if (string.IsNullOrEmpty(remoteId)) throw new ArgumentException("The remote id is missing.", nameof(remoteId));
            string normalizedEmail = NormalizeEmail(email);
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Hash(password, salt, Iterations);
            lock (_lock)
            {
                AccountFile file = Read();
                AccountRecord record = file.Accounts.FirstOrDefault(a => a.RemoteId == remoteId) ??
                                       file.Accounts.FirstOrDefault(a => a.Email == normalizedEmail);
                if (record == null)
                {
                    record = new AccountRecord { Id = Guid.NewGuid().ToString("N"), CreatedUtc = DateTime.UtcNow };
                    file.Accounts.Add(record);
                }
                record.RemoteId = remoteId;
                record.Email = normalizedEmail;
                if (!string.IsNullOrWhiteSpace(fullName)) record.FullName = fullName.Trim();
                else if (string.IsNullOrWhiteSpace(record.FullName)) record.FullName = normalizedEmail.Split('@')[0];
                record.PasswordHash = Convert.ToBase64String(hash);
                record.Salt = Convert.ToBase64String(salt);
                record.Iterations = Iterations;
                record.LastSignInUtc = DateTime.UtcNow;
                file.RememberedAccountId = keepSignedIn ? record.Id : null;
                _failedAttempts.Remove(normalizedEmail);
                _lockedUntil.Remove(normalizedEmail);
                Write(file);
                return ToInfo(record);
            }
        }
        // True for an account created while Supabase could not be reached, which Supabase does not know yet
        public static bool IsLocalOnly(string email)
        {
            string normalizedEmail = NormalizeEmail(email);
            lock (_lock)
            {
                AccountRecord record = Read().Accounts.FirstOrDefault(a => a.Email == normalizedEmail);
                return record != null && record.RemoteId == null;
            }
        }
        public static void LinkRemote(string email, string remoteId)
        {
            string normalizedEmail = NormalizeEmail(email);
            lock (_lock)
            {
                AccountFile file = Read();
                AccountRecord record = file.Accounts.FirstOrDefault(a => a.Email == normalizedEmail);
                if (record == null || record.RemoteId == remoteId) return;
                record.RemoteId = remoteId;
                TryWrite(file);
            }
        }
        public static string GetFullName(string email)
        {
            string normalizedEmail = NormalizeEmail(email);
            lock (_lock) return Read().Accounts.FirstOrDefault(a => a.Email == normalizedEmail)?.FullName;
        }
        // The email of the account used last, to fill in the sign in form
        public static string GetLastUsedEmail()
        {
            lock (_lock)
            {
                AccountRecord record = Read().Accounts.OrderByDescending(a => a.LastSignInUtc).FirstOrDefault();
                return record != null ? record.Email : null;
            }
        }
        //
        private static AccountInfo ToInfo(AccountRecord record)
        {
            return new AccountInfo(record.Id, record.FullName, record.Email) { RemoteId = record.RemoteId };
        }
        private static byte[] Hash(string password, byte[] salt, int iterations)
        {
            return Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations,
                                             HashAlgorithmName.SHA256, HashSize);
        }
        private static bool Verify(string password, AccountRecord record)
        {
            try
            {
                byte[] salt = Convert.FromBase64String(record.Salt);
                byte[] expected = Convert.FromBase64String(record.PasswordHash);
                byte[] actual = Hash(password, salt, record.Iterations > 0 ? record.Iterations : Iterations);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }
        private static AccountFile Read()
        {
            LastReadWarning = null;
            string fileName = FileName;
            if (!File.Exists(fileName)) return new AccountFile();
            try
            {
                AccountFile file = JsonSerializer.Deserialize<AccountFile>(File.ReadAllText(fileName), _jsonOptions);
                if (file == null) throw new JsonException("The account file is empty.");
                if (file.Accounts == null) file.Accounts = new List<AccountRecord>();
                file.Accounts.RemoveAll(a => a == null || string.IsNullOrEmpty(a.Id) || string.IsNullOrEmpty(a.Email));
                return file;
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException)
            {
                // A damaged file is kept beside, so that nothing is lost, and the accounts start anew
                string backup = fileName + ".damaged-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try { File.Move(fileName, backup); } catch (Exception) { }
                LastReadWarning = "The account file was damaged and was set aside as " + Path.GetFileName(backup) + ".";
                return new AccountFile();
            }
        }
        private static void Write(AccountFile file)
        {
            string fileName = FileName;
            Directory.CreateDirectory(Path.GetDirectoryName(fileName));
            file.Version = CurrentFileVersion;
            // Written beside and then moved, so that a failed write never leaves a half written file
            string temporary = fileName + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(file, _jsonOptions));
            File.Move(temporary, fileName, true);
        }
        private static void TryWrite(AccountFile file)
        {
            try
            {
                Write(file);
            }
            catch (Exception)
            {
                // The sign in itself succeeded; only the remembered account and the time are not kept
            }
        }


        // The stored form
        private sealed class AccountFile
        {
            public int Version { get; set; } = CurrentFileVersion;
            public string RememberedAccountId { get; set; }
            public List<AccountRecord> Accounts { get; set; } = new List<AccountRecord>();
        }
        private sealed class AccountRecord
        {
            public string Id { get; set; }
            public string RemoteId { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string PasswordHash { get; set; }
            public string Salt { get; set; }
            public int Iterations { get; set; }
            public DateTime CreatedUtc { get; set; }
            public DateTime LastSignInUtc { get; set; }
        }
    }
}
