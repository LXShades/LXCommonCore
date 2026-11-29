using LX.Common.Core;
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LX.Common.Core
{
    [NoAutoStaticsCleanup]
    public class GeoLog
    {
        public struct Data
        {
            /// <summary>
            /// Owning category
            /// </summary>
            public GeoLogCategory Category;

            /// <summary>
            /// Name of the data
            /// </summary>
            public string Name;

            /// <summary>
            /// Data value
            /// Box galore - we could possibly optimise later with pooled boxes, but that feels overkill right now.
            /// </summary>
            public object Value;
        }

        public struct Frame
        {
            /// <summary>
            /// Time.frameCount at this frame. This defines the beginning of the frame.
            /// It can differ subtly from Time.time, because during a FixedUpdate Time.time is fixedTime.
            /// The current preference is to ensure by-frame GeoLog captures, even if it means merging the variable fixedTime and Time.times
            /// </summary>
            public int FrameCount;

            /// <summary>
            /// Time.time of this frame
            /// </summary>
            public double Time;

            /// <summary>
            /// Data entries
            /// </summary>
            public List<Data> DataEntries;
        }

        public int maxNumFramesToRetain = 500;

        public List<Frame> frames = new();
        private GeoLogCategory activeCategory = null;

        public int latestFrameIndex = -1;

        public bool IsPaused { get; set; }

        public static GeoLog Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new GeoLog();
                return _instance;
            }
        }
        private static GeoLog _instance;

        private static StaticIniter staticIniter = new(() => _instance = null);

        private void LogGeneric<T>(string name, in T dataItem)
        {
            if (IsPaused)
                return;

            AddNewFrameIfNeeded();
            frames[latestFrameIndex].DataEntries.Add(new Data()
            {
                Name = name,
                Category = activeCategory,
                Value = dataItem
            });
        }

        /// <summary>
        /// Logs a piece of data. Depending on its type, there might be pretty visualisers for it. See other function overloads if you'd like to learn which specific types are visualised and how.
        /// </summary>
        public void Log<T>(string name, in T dataItem) => LogGeneric(name, dataItem);
        /// <summary>
        /// Logs pieces of data. Depending on its type, there might be pretty visualisers for it. See other function overloads if you'd like to learn which specific types are visualised and how.
        /// </summary>
        public void LogMulti<T1, T2>(string name1, in T1 data1, string name2, in T2 data2) { LogGeneric(name1, data1); LogGeneric(name2, data2); }
        /// <summary>
        /// Logs pieces of data. Depending on its type, there might be pretty visualisers for it. See other function overloads if you'd like to learn which specific types are visualised and how.
        /// </summary>
        public void LogMulti<T1, T2, T3>(string name1, in T1 data1, string name2, in T2 data2, string name3, in T3 data3) { LogGeneric(name1, data1); LogGeneric(name2, data2); LogGeneric(name3, data3); }
        /// <summary>
        /// Logs pieces of data. Depending on its type, there might be pretty visualisers for it. See other function overloads if you'd like to learn which specific types are visualised and how.
        /// </summary>
        public void LogMulti<T1, T2, T3, T4>(string name1, in T1 data1, string name2, in T2 data2, string name3, in T3 data3, string name4, in T4 data4) { LogGeneric(name1, data1); LogGeneric(name2, data2); LogGeneric(name3, data3); LogGeneric(name4, data4); }

        // specific data type functions, to make it clear they have special visualisation support
        /// <summary>
        /// Logs a ray. Rays are visualised as a normalized arrow
        /// </summary>
        public void Log(string name, in Ray ray) => LogGeneric(name, in ray);

        /// <summary>
        /// Logs an arrow. Similar to ray, but can be any length
        /// </summary>>
        public void LogArrow(string name, in Vector3 position, in Vector3 direction) => LogGeneric(name, new GeoLogShapes.Arrow() { Position = position, Direction = direction });

        /// <summary>
        /// Logs a sphere. Shorthand for Log(name, new PrettyLogShapes.Sphere())
        /// </summary>
        public void LogSphere(string name, in Vector3 position, float radius) => LogGeneric(name, new GeoLogShapes.Sphere() { Position = position, Radius = radius });

        public void AddNewFrameIfNeeded()
        {
            if (IsPaused)
                return;
            

            if (frames.Count == 0 || frames[latestFrameIndex].FrameCount != Time.frameCount)
            {
                if (frames.Count < maxNumFramesToRetain)
                {
                    frames.Add(new Frame() { FrameCount = Time.frameCount, Time = Time.time, DataEntries = new() });
                    latestFrameIndex = frames.Count - 1;
                }
                else
                {
                    latestFrameIndex = (latestFrameIndex + 1) % frames.Count;

                    // Recondition the frame as new, reusing the existing entry list
                    Frame frame = frames[latestFrameIndex];
                    frame.Time = Time.time;
                    frame.FrameCount = Time.frameCount;
                    frames[latestFrameIndex] = frame;

                    frames[latestFrameIndex].DataEntries.Clear();
                }
            }
        }

        public static GeoLogCategory OpenCategory(string categoryName)
        {
            Instance.activeCategory = new GeoLogCategory() { name = categoryName, parentCategory = Instance.activeCategory };
            return Instance.activeCategory;
        }

        internal void CloseCategory(GeoLogCategory category)
        {
            if (LXLog.ValidOrError(category == activeCategory, "Unexpected CloseCategory order. GeoLogCategory might not have been correctly disposed."))
                activeCategory = category.parentCategory;
        }
    }

    public class GeoLogShapes
    {
        public struct Sphere
        {
            public Vector3 Position;
            public float Radius;
        }

        public struct Arrow
        {
            public Arrow(in Vector3 position, in Vector3 direction) { Position = position; Direction = direction; }
            public Vector3 Position;
            public Vector3 Direction;
        }
    }

    public class GeoLogCategory : IDisposable
    {
        public string name;
        public GeoLogCategory parentCategory;

        public void Dispose() => GeoLog.Instance.CloseCategory(this);
    }
}
