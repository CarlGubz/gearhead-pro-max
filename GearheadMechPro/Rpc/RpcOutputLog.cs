// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using System;
using System.Collections.Generic;

namespace GearheadMechPro.Rpc
{
    // The lines the output window of the main form shows, numbered, for the web front. A session that runs for
    // a browser has no window anyone looks at, so the messages of the meshers, the imports and the analyses are
    // kept here as well, and the web front reads the ones it has not seen yet by their sequence number. The
    // output window keeps its own copy, so clearing it clears nothing here.
    public static class RpcOutputLog
    {
        // Variables
        private const int MaximumLines = 5000;
        private static readonly object _lock = new object();
        private static readonly LinkedList<Tuple<long, string, bool>> _lines = new LinkedList<Tuple<long, string, bool>>();
        private static long _lastSequence = 0;


        // Static methods
        public static void Append(string line, bool isError)
        {
            if (line == null) return;
            lock (_lock)
            {
                _lastSequence++;
                _lines.AddLast(Tuple.Create(_lastSequence, line, isError));
                while (_lines.Count > MaximumLines) _lines.RemoveFirst();
            }
        }
        // The lines after the given sequence number, at most maxLines of the oldest ones, as a JSON object with
        // the sequence number to ask from next time
        public static string GetSince(long sequence, int maxLines)
        {
            if (maxLines <= 0) maxLines = 500;
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            lock (_lock)
            {
                long next = sequence;
                bool truncated = _lines.Count > 0 && _lines.First.Value.Item1 > sequence + 1 && sequence > 0;
                writer.BeginArray("lines");
                int count = 0;
                foreach (Tuple<long, string, bool> entry in _lines)
                {
                    if (entry.Item1 <= sequence) continue;
                    if (count >= maxLines) break;
                    writer.BeginObject();
                    writer.WriteValue("seq", (double)entry.Item1);
                    writer.WriteValue("text", entry.Item2);
                    writer.WriteValue("isError", entry.Item3);
                    writer.EndObject();
                    next = entry.Item1;
                    count++;
                }
                writer.EndArray();
                writer.WriteValue("next", (double)next);
                writer.WriteValue("last", (double)_lastSequence);
                writer.WriteValue("truncated", truncated);
            }
            writer.EndObject();
            return writer.ToString();
        }
    }
}
