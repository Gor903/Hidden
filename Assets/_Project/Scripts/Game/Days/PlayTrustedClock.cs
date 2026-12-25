#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.Android;

namespace Hidden.Game
{
    // Google's TrustedTime through JNI; its task is polled, so no Java callback ever reaches the game.
    sealed class PlayTrustedClock : ITrustedClock
    {
        const string EntryClass = "com.google.android.gms.time.TrustedTime";

        AndroidJavaObject task;
        AndroidJavaObject client;

        public ClockState State
        {
            get
            {
                if (client != null) return ClockState.Ready;
                if (task == null) return ClockState.Off;
                try
                {
                    if (!task.Call<bool>("isComplete")) return ClockState.Connecting;
                    if (task.Call<bool>("isSuccessful")) client = task.Call<AndroidJavaObject>("getResult");
                }
                catch (Exception)
                {
                    Drop(ref client);
                }
                Drop(ref task);
                return client != null ? ClockState.Ready : ClockState.Off;
            }
        }

        public void Connect()
        {
            Drop(ref task);
            Drop(ref client);
            try
            {
                // The application, not the activity: it outlives a restart of the activity and matches only one overload.
                using (AndroidJavaObject app = AndroidApplication.currentContext.Call<AndroidJavaObject>("getApplicationContext"))
                using (var entry = new AndroidJavaClass(EntryClass))
                    task = entry.CallStatic<AndroidJavaObject>("createClient", app);
            }
            // A phone without Play services lands here; the day stays unknown and the next try comes later.
            catch (Exception)
            {
                Drop(ref task);
            }
        }

        public long? UnixMillis()
        {
            if (client == null) return null;
            try
            {
                using (AndroidJavaObject millis = client.Call<AndroidJavaObject>("computeCurrentUnixEpochMillis"))
                    return millis?.Call<long>("longValue");
            }
            catch (Exception)
            {
                Drop(ref client);
                return null;
            }
        }

        static void Drop(ref AndroidJavaObject held)
        {
            held?.Dispose();
            held = null;
        }
    }
}
#endif
