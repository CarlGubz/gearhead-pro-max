// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using GearheadMechPro.Commands;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GearheadMechPro
{
    // What the web front (GearheadMechPro.Web) needs from a session that runs without a window, beyond the
    // Python API: a viewport of the size of the browser canvas, the camera moved by the mouse of the browser, a
    // pick at a pixel of the picture, and the Undo, Redo and Regenerate of the Edit menu, which have no API of
    // their own. Everything here is reached through the web_app tool of the automation server.
    public partial class FrmMain
    {
        // Variables
        public const int MinAutomationViewportSize = 64;
        public const int MaxAutomationViewportSize = 4096;
        // The width that the tool bar of the browser covers at the right of the 3D view; null for that of this window
        private int? _automationRightOverlayWidth;


        // Viewport
        public Size GetAutomationViewportSize()
        {
            return InvokeIfRequired(() => _vtk == null ? Size.Empty : _vtk.ClientSize);
        }
        // The form is resized by the difference, so the panels beside the 3D view keep their size. A window cannot
        // be made larger than the desktop allows, so the size that was reached is returned and the browser scales
        // the picture and its picks by it
        public Size SetAutomationViewportSize(int width, int height, int? rightOverlayWidth = null)
        {
            width = Math.Min(MaxAutomationViewportSize, Math.Max(MinAutomationViewportSize, width));
            height = Math.Min(MaxAutomationViewportSize, Math.Max(MinAutomationViewportSize, height));
            return InvokeIfRequired(() =>
            {
                if (_vtk == null) throw new CaeException("The 3D view is not available.");
                // Nobody sees the output of a session without a window; the browser reads it from the log. Its height goes to
                // the 3D view, which a desktop of a server, often low, limits otherwise
                if (_cmdOptions.ShowGui == "No") splitContainer2.Panel2Collapsed = true;
                // With a window the output takes a quarter of the height at most, and with it a part of every change: each
                // attempt leaves a quarter of what was missing before it, and one pixel may change the output only
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    Size current = _vtk.ClientSize;
                    int deltaWidth = width - current.Width;
                    int deltaHeight = height - current.Height;
                    if (deltaWidth == 0 && deltaHeight == 0) break;
                    //
                    if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
                    Size before = Size;
                    Size = new Size(Math.Max(200, Size.Width + deltaWidth), Math.Max(200, Size.Height + deltaHeight));
                    PerformLayout();
                    if (Size == before) break;    // the desktop allows no larger window
                }
                if (rightOverlayWidth.HasValue)
                {
                    _automationRightOverlayWidth = Math.Min(rightOverlayWidth.Value, _vtk.ClientSize.Width / 2);
                    PositionViewsToolStrip();
                }
                return _vtk.ClientSize;
            });
        }
        // Moves the camera the way the mouse of the 3D view does and returns its parameters afterwards, in the order
        // of pmx.view.get_parameters. Panning is in pixels of the viewport; zooming keeps the pixel under the mouse
        // in place, as the mouse wheel does
        public double[] MoveAutomationCamera(double[] camera, string orientation, bool zoomToFit, double azimuth,
                                             double elevation, double roll, double panX, double panY, double zoom,
                                             double zoomX, double zoomY)
        {
            return InvokeIfRequired(() =>
            {
                if (_vtk == null) throw new CaeException("The 3D view is not available.");
                if (camera != null)
                {
                    if (camera.Length != 10) throw new CaeException("A camera has the 10 values get_parameters returns.");
                    SetCamera(camera);
                }
                if (!string.IsNullOrEmpty(orientation)) SetStandardView(orientation, false);
                if (zoomToFit) SetZoomToFit(false);
                if (azimuth != 0 || elevation != 0 || roll != 0) _vtk.Rotate(azimuth, elevation, roll);
                if (panX != 0 || panY != 0 || (zoom > 0 && zoom != 1))
                {
                    double[] parameters = GetCamera();
                    Size size = _vtk.ClientSize;
                    if (parameters != null && size.Height > 0)
                    {
                        double[] position = { parameters[0], parameters[1], parameters[2] };
                        double[] focalPoint = { parameters[3], parameters[4], parameters[5] };
                        double[] viewUp = Normalize(new double[] { parameters[6], parameters[7], parameters[8] });
                        double scale = parameters[9];
                        double[] direction = Normalize(Subtract(focalPoint, position));
                        double[] right = Normalize(Cross(direction, viewUp));
                        double[] up = Normalize(Cross(right, direction));
                        double worldPerPixel = 2 * scale / size.Height;
                        // The model follows the mouse, so the camera moves the other way
                        double[] shift = Add(Multiply(right, -panX * worldPerPixel), Multiply(up, panY * worldPerPixel));
                        if (zoom > 0 && zoom != 1)
                        {
                            // The point under the mouse stays where it is: the focal point moves towards it by the part
                            // of the distance the zoom takes away
                            double offsetX = (zoomX - size.Width / 2.0) * worldPerPixel;
                            double offsetY = (size.Height / 2.0 - zoomY) * worldPerPixel;
                            double[] towards = Add(Multiply(right, offsetX), Multiply(up, offsetY));
                            shift = Add(shift, Multiply(towards, 1 - 1 / zoom));
                            scale /= zoom;
                        }
                        position = Add(position, shift);
                        focalPoint = Add(focalPoint, shift);
                        SetViewParameters(false, position, focalPoint, up, scale);
                    }
                }
                return GetCamera();
            });
        }
        public string RenderAutomationImage(string fileName, bool transparentBackground)
        {
            if (_vtk == null) throw new CaeException("The 3D view is not available.");
            string directory = Path.GetDirectoryName(fileName);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory)) Directory.CreateDirectory(directory);
            InvokeIfRequired(() => _vtk.RenderToPNG(fileName, transparentBackground, 1));
            return fileName;
        }
        // The part under a pixel of the viewport, with the picked point and the viewing direction, which is what
        // pmx.create.selection_by_pick takes. The pixel is counted from the top left corner, as the mouse is
        public bool PickAutomationPoint(int x, int y, out double[] point, out double[] direction, out string partName)
        {
            double[] pickedPoint = null;
            double[] pickedDirection = null;
            string pickedPart = null;
            bool hit = InvokeIfRequired(() =>
            {
                if (_vtk == null || _vtk.NativeMirror == null) throw new CaeException("The 3D view is not available.");
                _vtk.NativeMirror.SetSectionViewPickMode(false, false);
                return _vtk.NativeMirror.PickPoint(x, FromBottom(y), 1, false, null, out pickedPoint, out pickedDirection,
                                                   out pickedPart, out _);
            });
            point = pickedPoint;
            direction = pickedDirection;
            partName = pickedPart;
            return hit;
        }
        // The six frustum planes of a box dragged over the viewport, as origin and normal, which is what
        // pmx.create.selection_by_area takes, and the parts drawn inside it
        public string[] PickAutomationArea(int x1, int y1, int x2, int y2, out double[][] planes)
        {
            double[][] pickedPlanes = null;
            string[] names = InvokeIfRequired(() =>
            {
                if (_vtk == null || _vtk.NativeMirror == null) throw new CaeException("The 3D view is not available.");
                y1 = FromBottom(y1);
                y2 = FromBottom(y2);
                return _vtk.NativeMirror.PickArea(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2),
                                                  out pickedPlanes);
            });
            planes = pickedPlanes;
            return names;
        }
        // The browser counts the pixels of the picture from the top, the native view from the bottom
        private int FromBottom(int y) { return _vtk.ClientSize.Height - 1 - y; }
        private double[] GetCamera()
        {
            double[] position;
            double[] focalPoint;
            double[] viewUp;
            double parallelScale;
            _vtk.GetViewParameters(out position, out focalPoint, out viewUp, out parallelScale);
            if (position == null || focalPoint == null || viewUp == null) return null;
            double[] parameters = new double[10];
            Array.Copy(position, 0, parameters, 0, 3);
            Array.Copy(focalPoint, 0, parameters, 3, 3);
            Array.Copy(viewUp, 0, parameters, 6, 3);
            parameters[9] = parallelScale;
            return parameters;
        }
        private void SetCamera(double[] parameters)
        {
            _vtk.SetViewParameters(false, new double[] { parameters[0], parameters[1], parameters[2] },
                                   new double[] { parameters[3], parameters[4], parameters[5] },
                                   new double[] { parameters[6], parameters[7], parameters[8] }, parameters[9]);
        }
        private static double[] Add(double[] a, double[] b) { return new double[] { a[0] + b[0], a[1] + b[1], a[2] + b[2] }; }
        private static double[] Subtract(double[] a, double[] b) { return new double[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] }; }
        private static double[] Multiply(double[] a, double f) { return new double[] { a[0] * f, a[1] * f, a[2] * f }; }
        private static double[] Cross(double[] a, double[] b)
        {
            return new double[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        }
        private static double[] Normalize(double[] a)
        {
            double length = Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]);
            return length == 0 ? a : new double[] { a[0] / length, a[1] / length, a[2] / length };
        }


        // Edit menu
        // What the Undo and Redo menu items say, null for one that is disabled
        public void GetAutomationUndoRedo(out string undo, out string redo)
        {
            string undoText = null;
            string redoText = null;
            InvokeIfRequired(() =>
            {
                if (tsmiUndo.Enabled) undoText = tsmiUndo.Text;
                if (tsmiRedo.Enabled) redoText = tsmiRedo.Text;
            });
            undo = undoText;
            redo = redoText;
        }
        // Edit - Undo, with the regenerate type the dialog would have asked for given by the caller
        public void AutomationUndo(RegenerateTypeEnum regenerateType)
        {
            bool started = InvokeIfRequired(() =>
            {
                if (!SetStateWorking(Globals.UndoingText)) return false;
                _modelTree.ScreenUpdating = false;
                return true;
            });
            if (!started) throw new CaeException("Gearhead Mech Pro is busy: " + GetStateText());
            try
            {
                _controller.UndoHistory(regenerateType);
            }
            finally
            {
                InvokeIfRequired(() =>
                {
                    SetStateReady(Globals.UndoingText);
                    _modelTree.ScreenUpdating = true;
                    _modelTree.RegenerateTree(_controller.Model, _controller.Jobs, _controller.CurrentResult);
                    SetMenuAndToolStripVisibility();
                    RedrawSelectedSymbols();
                });
            }
        }
        // Edit - Redo
        public void AutomationRedo()
        {
            _controller.RedoHistory();
            InvokeIfRequired(() => SetMenuAndToolStripVisibility());
        }
        // Edit - Regenerate History. It waits for the regeneration, where the menu item returns at once, so the
        // caller is answered when the model is rebuilt
        public void AutomationRegenerate(RegenerateTypeEnum regenerateType)
        {
            bool started = InvokeIfRequired(() =>
            {
                CloseAllForms();
                Clear3D();
                if (!SetStateWorking(Globals.RegeneratingText)) return false;
                _modelTree.ScreenUpdating = false;
                return true;
            });
            if (!started) throw new CaeException("Gearhead Mech Pro is busy: " + GetStateText());
            try
            {
                _controller.RegenerateHistoryCommands(false, false, regenerateType);
                InvokeIfRequired(() => UpdateResultMenus());
            }
            finally
            {
                InvokeIfRequired(() =>
                {
                    SetZoomToFit(false);
                    SetStateReady(Globals.RegeneratingText);
                    _modelTree.ScreenUpdating = true;
                    RegenerateTree();
                    SetMenuAndToolStripVisibility();
                    RedrawSelectedSymbols();
                    if (_controller.CurrentResult != null) SelectFirstComponentOfFirstFieldOutput();
                });
            }
        }
        private string GetStateText()
        {
            return InvokeIfRequired(() => tsslState.Text);
        }


        // View toolbar and View menu
        // The items of the 3D view's tool bars and of View - Items that act at once, without a dialog: the edge
        // display, nodes, the section view, part visibility, the item labels, the increment buttons of the results.
        // Only these may be clicked from the web front; an item that opens a dialog is not among them
        public static readonly string[] AutomationViewItemNames =
        {
            "tsbShowWireframeEdges", "tsbShowElementEdges", "tsbShowModelEdges", "tsbShowNoEdges", "tsbShowNodes",
            "tsbSectionView", "tsbShowAllParts", "tsbHideAllParts", "tsbInvertVisibleParts", "tsbArrangeAnnotations",
            "tsbRemoveAnnotations", "tsmiViewVertexIds", "tsmiViewEdgeIds", "tsmiViewSurfaceIds", "tsmiViewPartIds",
            "tsmiViewPartNames", "tsmiViewNodeIds", "tsmiViewElementIds", "tsbResultsUndeformedWireframe",
            "tsbResultsUndeformedSolid", "tsbFirstStepIncrement", "tsbPreviousStepIncrement", "tsbNextStepIncrement",
            "tsbLastStepIncrement"
        };
        public static readonly string[] AutomationComboNames = { "tscbColorBy", "tscbSymbols" };

        public sealed class AutomationViewItem
        {
            public string Name;
            public string Text;
            public bool Checked;
            public bool Enabled;
            public bool Available;
        }
        public sealed class AutomationCombo
        {
            public string Name;
            public string[] Items;
            public string Selected;
            public bool Enabled;
        }
        public List<AutomationViewItem> GetAutomationViewItems()
        {
            return InvokeIfRequired(() =>
            {
                List<AutomationViewItem> items = new List<AutomationViewItem>();
                foreach (string name in AutomationViewItemNames)
                {
                    ToolStripItem item = FindToolStripItem(name);
                    if (item == null) continue;
                    ToolStripButton button = item as ToolStripButton;
                    ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                    items.Add(new AutomationViewItem
                    {
                        Name = name,
                        Text = item.Text,
                        Checked = button != null ? button.Checked : menuItem != null && menuItem.Checked,
                        Enabled = item.Enabled,
                        // A tool bar hidden for the current view (the results tool bar in the geometry) is not offered
                        Available = item.Available && (item.Owner == null || item.Owner.Visible || item.Owner is ToolStripDropDown)
                    });
                }
                return items;
            });
        }
        public List<AutomationCombo> GetAutomationCombos()
        {
            return InvokeIfRequired(() =>
            {
                List<AutomationCombo> combos = new List<AutomationCombo>();
                foreach (string name in AutomationComboNames)
                {
                    ToolStripComboBox combo = FindToolStripItem(name) as ToolStripComboBox;
                    if (combo == null) continue;
                    string[] items = new string[combo.Items.Count];
                    for (int i = 0; i < items.Length; i++) items[i] = combo.Items[i].ToString();
                    combos.Add(new AutomationCombo
                    {
                        Name = name,
                        Items = items,
                        Selected = combo.SelectedItem == null ? "" : combo.SelectedItem.ToString(),
                        Enabled = combo.Enabled
                    });
                }
                return combos;
            });
        }
        // Clicks one of the items above as the user would. A message box it would show is answered as an unattended
        // run answers it, so nothing waits for a click nobody can make
        public void ClickAutomationViewItem(string name)
        {
            if (Array.IndexOf(AutomationViewItemNames, name) < 0)
                throw new CaeException("The item " + name + " cannot be clicked from the web front.");
            InvokeIfRequired(() =>
            {
                ToolStripItem item = FindToolStripItem(name);
                if (item == null || !item.Enabled) throw new CaeException("The item " + name + " is not available now.");
                bool wasNonInteractive = MessageBoxes.IsNonInteractiveThread;
                MessageBoxes.IsNonInteractiveThread = true;
                try
                {
                    item.PerformClick();
                }
                finally
                {
                    MessageBoxes.IsNonInteractiveThread = wasNonInteractive;
                }
            });
        }
        public void SelectAutomationComboItem(string name, string value)
        {
            if (Array.IndexOf(AutomationComboNames, name) < 0)
                throw new CaeException("The list " + name + " cannot be set from the web front.");
            InvokeIfRequired(() =>
            {
                ToolStripComboBox combo = FindToolStripItem(name) as ToolStripComboBox;
                if (combo == null || !combo.Enabled) throw new CaeException("The list " + name + " is not available now.");
                int index = -1;
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    if (combo.Items[i].ToString() == value) index = i;
                }
                if (index < 0) throw new CaeException("The list " + name + " has no item " + value + ".");
                bool wasNonInteractive = MessageBoxes.IsNonInteractiveThread;
                MessageBoxes.IsNonInteractiveThread = true;
                try
                {
                    combo.SelectedIndex = index;
                }
                finally
                {
                    MessageBoxes.IsNonInteractiveThread = wasNonInteractive;
                }
            });
        }
        private ToolStripItem FindToolStripItem(string name)
        {
            System.Reflection.FieldInfo field = typeof(FrmMain).GetField(name, System.Reflection.BindingFlags.Instance |
                                                                               System.Reflection.BindingFlags.NonPublic);
            return field == null ? null : field.GetValue(this) as ToolStripItem;
        }
        // The section view at a plane, or off
        public void SetAutomationSectionView(double[] point, double[] normal)
        {
            _controller.SetAutomationSectionView(point, normal);
        }
        public void RemoveAutomationSectionView()
        {
            if (_controller.IsSectionViewActive()) _controller.RemoveSectionView();
        }
        public double[][] GetAutomationSectionView(out bool isActive)
        {
            double[][] plane = _controller.GetAutomationSectionView();
            isActive = plane != null;
            return plane ?? _controller.GetAutomationDefaultSectionView();
        }
    }
}
