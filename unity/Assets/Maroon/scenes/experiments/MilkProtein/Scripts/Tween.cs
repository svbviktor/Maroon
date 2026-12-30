// Tween — tiny coroutine tween helpers for experiment animations (pouring, seating, flashes).
// Each tween applies instantly when invoked outside Play mode, so edit-time tests stay synchronous.
using System;
using System.Collections;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public static class Tween
    {
        static float Ease(float k) { return Mathf.SmoothStep(0f, 1f, k); }

        public static IEnumerator MoveLocal(Transform t, Vector3 to, float dur, Action done = null)
        {
            if (t == null) { done?.Invoke(); yield break; }
            if (!Application.isPlaying) { t.localPosition = to; done?.Invoke(); yield break; }
            Vector3 from = t.localPosition;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                t.localPosition = Vector3.Lerp(from, to, Ease(e / dur));
                yield return null;
            }
            t.localPosition = to; done?.Invoke();
        }

        public static IEnumerator MoveWorld(Transform t, Vector3 to, float dur, Action done = null)
        {
            if (t == null) { done?.Invoke(); yield break; }
            if (!Application.isPlaying) { t.position = to; done?.Invoke(); yield break; }
            Vector3 from = t.position;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                t.position = Vector3.Lerp(from, to, Ease(e / dur));
                yield return null;
            }
            t.position = to; done?.Invoke();
        }

        public static IEnumerator RotateLocal(Transform t, Quaternion to, float dur, Action done = null)
        {
            if (t == null) { done?.Invoke(); yield break; }
            if (!Application.isPlaying) { t.localRotation = to; done?.Invoke(); yield break; }
            Quaternion from = t.localRotation;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                t.localRotation = Quaternion.Slerp(from, to, Ease(e / dur));
                yield return null;
            }
            t.localRotation = to; done?.Invoke();
        }

        public static IEnumerator Wait(float dur, Action done = null)
        {
            if (!Application.isPlaying) { done?.Invoke(); yield break; }
            yield return new WaitForSeconds(dur);
            done?.Invoke();
        }
    }
}
