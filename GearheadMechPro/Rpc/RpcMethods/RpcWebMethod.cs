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
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace GearheadMechPro.Rpc
{
    // The methods of the web front (GearheadMechPro.Web). A browser shows the viewport of a session that runs
    // without a window and drives it with its own mouse, so it needs what the window does with the mouse - the
    // camera, the picture, a pick at a pixel - and the Edit menu commands that the Python API has no call for.
    // The model itself is still changed only through the Python API.
    //
    // Two methods, so that the one that only reports is answered while another call holds the turn:
    //   web       render, pick, undo, redo, regenerate        waits its turn like any call that reaches the model
    //   webinfo   state, output                               answered at once, also while the session is busy
    public static class RpcWebMethod
    {
        // Variables
        public static readonly string[] Parameters =
        {
            "action", "width", "height", "camera", "orientation", "zoom_to_fit", "azimuth", "elevation", "roll",
            "pan_x", "pan_y", "zoom", "zoom_x", "zoom_y", "file_name", "transparent_background", "render", "x", "y",
            "x2", "y2", "regenerate_type", "item", "combo", "value", "point", "normal",
            "right_overlay"
        };
        public static readonly string[] InfoParameters = { "action", "since", "max_lines" };
        public static readonly string[] Actions =
        {
            "render", "pick", "undo", "redo", "regenerate", "view_items", "click", "combo", "section", "section_off"
        };
        // The actions that run on the thread that owns the window
        public static readonly string[] UiThreadActions = { "render", "pick", "view_items", "click", "combo", "section", "section_off" };
        public static readonly string[] InfoActions = { "state", "output" };
        private static readonly string[] RegenerateTypes = { "All", "PreProcess", "Analysis", "PostProcess" };


        // Static methods
        public static bool IsInfoAction(string action)
        {
            return Array.IndexOf(InfoActions, action) >= 0;
        }
        // Runs on the thread that owns the window: the renderer may only be read there
        public static string ExecuteOnUiThread(RpcRequest request, RpcServer server)
        {
            string action = request.RequireOneOf("action", UiThreadActions);
            FrmMain form = RequireForm(server);
            if (action == "render") return Render(request, form);
            if (action == "pick") return Pick(request, form);
            if (action == "click") form.ClickAutomationViewItem(request.RequireString("item"));
            else if (action == "combo") form.SelectAutomationComboItem(request.RequireString("combo"), request.RequireString("value"));
            else if (action == "section")
            {
                double[] point = request.GetDoubleArray("point");
                double[] normal = request.GetDoubleArray("normal");
                bool active;
                double[][] current = form.GetAutomationSectionView(out active);
                if (point == null) point = current[0];
                if (normal == null) normal = current[1];
                if (point.Length != 3 || normal.Length != 3)
                    throw new RpcException(RpcErrorCode.InvalidParams, "point and normal must have 3 coordinates each.");
                if (normal[0] == 0 && normal[1] == 0 && normal[2] == 0)
                    throw new RpcException(RpcErrorCode.InvalidParams, "The normal of the section plane may not be zero.");
                form.SetAutomationSectionView(point, normal);
            }
            else if (action == "section_off") form.RemoveAutomationSectionView();
            return GetViewItems(form);
        }
        // The view items, the two lists of the tool bar and the section view, as the web front shows them
        private static string GetViewItems(FrmMain form)
        {
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            writer.BeginArray("items");
            foreach (FrmMain.AutomationViewItem item in form.GetAutomationViewItems())
            {
                writer.BeginObject();
                writer.WriteValue("name", item.Name);
                writer.WriteValue("text", item.Text ?? "");
                writer.WriteValue("checked", item.Checked);
                writer.WriteValue("enabled", item.Enabled);
                writer.WriteValue("available", item.Available);
                writer.EndObject();
            }
            writer.EndArray();
            writer.BeginArray("combos");
            foreach (FrmMain.AutomationCombo combo in form.GetAutomationCombos())
            {
                writer.BeginObject();
                writer.WriteValue("name", combo.Name);
                writer.WriteRawValue("items", ToJson(combo.Items));
                writer.WriteValue("selected", combo.Selected ?? "");
                writer.WriteValue("enabled", combo.Enabled);
                writer.EndObject();
            }
            writer.EndArray();
            bool active;
            double[][] plane = null;
            try
            {
                plane = form.GetAutomationSectionView(out active);
            }
            catch (Exception)
            {
                active = false;    // no model to cut
            }
            writer.BeginObject("section");
            writer.WriteValue("active", active);
            writer.WriteRawValue("point", ToJson(plane == null ? null : plane[0]));
            writer.WriteRawValue("normal", ToJson(plane == null ? null : plane[1]));
            writer.EndObject();
            writer.EndObject();
            return writer.ToString();
        }
        // Runs on the connection thread, as a scripted call does: undo and regenerate run the command history
        public static string Execute(RpcRequest request, RpcServer server)
        {
            string action = request.RequireOneOf("action", new string[] { "undo", "redo", "regenerate" });
            FrmMain form = RequireForm(server);
            if (action == "undo") form.AutomationUndo(GetRegenerateType(request));
            else if (action == "redo") form.AutomationRedo();
            else form.AutomationRegenerate(GetRegenerateType(request));
            return GetState(server);
        }
        public static string ExecuteInfo(RpcRequest request, RpcServer server)
        {
            string action = request.RequireOneOf("action", InfoActions);
            if (action == "output")
            {
                long since = request.GetInt("since", 0);
                int maxLines = request.GetInt("max_lines", 500);
                return RpcOutputLog.GetSince(since, maxLines);
            }
            return GetState(server);
        }
        private static string Render(RpcRequest request, FrmMain form)
        {
            Size size;
            if (request.Has("width") || request.Has("height") || request.Has("right_overlay"))
            {
                Size current = form.GetAutomationViewportSize();
                int? rightOverlayWidth = null;
                if (request.Has("right_overlay")) rightOverlayWidth = Math.Max(0, request.GetInt("right_overlay", 0));
                size = form.SetAutomationViewportSize(request.GetInt("width", current.Width),
                                                      request.GetInt("height", current.Height), rightOverlayWidth);
            }
            else size = form.GetAutomationViewportSize();
            //
            double[] camera = form.MoveAutomationCamera(request.GetDoubleArray("camera"),
                                                        request.GetString("orientation", null),
                                                        request.GetBool("zoom_to_fit", false),
                                                        request.GetDouble("azimuth", 0), request.GetDouble("elevation", 0),
                                                        request.GetDouble("roll", 0), request.GetDouble("pan_x", 0),
                                                        request.GetDouble("pan_y", 0), request.GetDouble("zoom", 1),
                                                        request.GetDouble("zoom_x", size.Width / 2.0),
                                                        request.GetDouble("zoom_y", size.Height / 2.0));
            //
            string fileName = null;
            if (request.GetBool("render", true))
            {
                fileName = request.GetString("file_name", null);
                if (fileName == null)
                {
                    string directory = Path.Combine(Path.GetTempPath(), "GearheadMechPro", "web");
                    fileName = Path.Combine(directory, "viewport_" + Guid.NewGuid().ToString("N") + ".png");
                }
                else if (!Path.GetExtension(fileName).Equals(".png", StringComparison.OrdinalIgnoreCase))
                    throw new RpcException(RpcErrorCode.InvalidParams, "The argument file_name must name a .png file.");
                form.RenderAutomationImage(fileName, request.GetBool("transparent_background", false));
            }
            //
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            writer.WriteValue("fileName", fileName ?? "");
            writer.WriteValue("width", size.Width);
            writer.WriteValue("height", size.Height);
            writer.WriteRawValue("camera", ToJson(camera));
            writer.EndObject();
            return writer.ToString();
        }
        private static string Pick(RpcRequest request, FrmMain form)
        {
            int x = RequireInt(request, "x");
            int y = RequireInt(request, "y");
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            if (request.Has("x2") || request.Has("y2"))
            {
                int x2 = RequireInt(request, "x2");
                int y2 = RequireInt(request, "y2");
                double[][] planes;
                string[] parts = form.PickAutomationArea(x, y, x2, y2, out planes);
                writer.WriteValue("kind", "area");
                writer.WriteValue("hit", parts != null && parts.Length > 0);
                writer.WriteRawValue("parts", ToJson(parts));
                StringBuilder planesJson = new StringBuilder("[");
                if (planes != null)
                {
                    for (int i = 0; i < planes.Length; i++)
                    {
                        if (i > 0) planesJson.Append(',');
                        planesJson.Append(ToJson(planes[i]));
                    }
                }
                planesJson.Append(']');
                writer.WriteRawValue("planes", planesJson.ToString());
                // Counted the way the browser draws the box: completely inside when dragged to the right
                writer.WriteValue("completelyInside", x < x2);
            }
            else
            {
                double[] point;
                double[] direction;
                string partName;
                bool hit = form.PickAutomationPoint(x, y, out point, out direction, out partName);
                writer.WriteValue("kind", "point");
                writer.WriteValue("hit", hit);
                writer.WriteRawValue("point", ToJson(point));
                writer.WriteRawValue("direction", ToJson(direction));
                writer.WriteValue("part", partName ?? "");
            }
            writer.EndObject();
            return writer.ToString();
        }
        private static string GetState(RpcServer server)
        {
            FrmMain form = RequireForm(server);
            Controller controller = server.Controller;
            string undo;
            string redo;
            form.GetAutomationUndoRedo(out undo, out redo);
            Size size = form.GetAutomationViewportSize();
            string busyReason = server.GetUiThread().GetBusyReason(Math.Min(2, Math.Max(1, server.RequestTimeout)));
            //
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            writer.WriteValue("canUndo", undo != null);
            writer.WriteValue("undoText", undo ?? "Undo");
            writer.WriteValue("canRedo", redo != null);
            writer.WriteValue("redoText", redo ?? "Redo");
            writer.WriteValue("isIdle", string.IsNullOrEmpty(busyReason));
            writer.WriteValue("busyReason", busyReason ?? "");
            writer.WriteValue("hasUnsavedChanges", controller != null && controller.ModelChanged);
            writer.WriteValue("fileName", controller == null || controller.OpenedFileName == null ? "" : controller.OpenedFileName);
            writer.WriteValue("viewportWidth", size.Width);
            writer.WriteValue("viewportHeight", size.Height);
            writer.WriteValue("outputSequence", (double)GetLastOutputSequence());
            writer.EndObject();
            return writer.ToString();
        }
        private static long GetLastOutputSequence()
        {
            string json = RpcOutputLog.GetSince(long.MaxValue - 1, 1);
            object document;
            string error;
            if (!JsonReader.TryParse(json, out document, out error)) return 0;
            return (long)JsonReader.GetDouble(document, "last", 0);
        }
        private static RegenerateTypeEnum GetRegenerateType(RpcRequest request)
        {
            if (!request.Has("regenerate_type")) return RegenerateTypeEnum.All;
            string type = request.RequireOneOf("regenerate_type", RegenerateTypes);
            return (RegenerateTypeEnum)Enum.Parse(typeof(RegenerateTypeEnum), type);
        }
        private static FrmMain RequireForm(RpcServer server)
        {
            if (server.Form == null) throw new RpcException(RpcErrorCode.NotAllowed, "This session has no main form.");
            return server.Form;
        }
        private static int RequireInt(RpcRequest request, string name)
        {
            if (!request.Has(name)) throw new RpcException(RpcErrorCode.InvalidParams, "The argument " + name + " is required.");
            return request.GetInt(name, 0);
        }
        private static string ToJson(double[] values)
        {
            if (values == null) return "null";
            StringBuilder text = new StringBuilder("[");
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) text.Append(',');
                double value = values[i];
                text.Append(double.IsNaN(value) || double.IsInfinity(value) ? "null"
                                                                              : value.ToString("R", CultureInfo.InvariantCulture));
            }
            return text.Append(']').ToString();
        }
        private static string ToJson(string[] values)
        {
            JsonWriter writer = new JsonWriter();
            writer.BeginArray();
            if (values != null) foreach (string value in values) writer.WriteValue(value ?? "");
            writer.EndArray();
            return writer.ToString();
        }
    }
}
