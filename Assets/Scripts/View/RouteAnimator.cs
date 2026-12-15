using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonKeys
{
    /// <summary>Plays a list of TraceSteps on a DungeonView: the same list that is written to the trace files.</summary>
    public class RouteAnimator : MonoBehaviour
    {
        Coroutine running;
        public bool IsPlaying => running != null;

        public void Play(List<TraceStep> steps, DungeonView view, Color routeColor, float stepSeconds,
                         Action<int> onStep, Action onDone = null)
        {
            Stop();
            running = StartCoroutine(Run(steps, view, routeColor, stepSeconds, onStep, onDone));
        }

        public void Stop()
        {
            if (running != null) StopCoroutine(running);
            running = null;
        }

        IEnumerator Run(List<TraceStep> steps, DungeonView view, Color route, float dt, Action<int> onStep, Action onDone)
        {
            view.ClearHighlights();
            var gold = new Color(1f, 0.92f, 0.45f);
            for (int i = 0; i < steps.Count; i++)
            {
                var s = steps[i];
                switch (s.Kind)
                {
                    case StepKind.Start:
                        view.ShowToken(s.Room);
                        view.HighlightRoom(s.Room, route);
                        break;
                    case StepKind.OpenLock:
                        view.HighlightDoor(s.DoorIndex, gold);
                        break;
                    case StepKind.Move:
                        view.HighlightDoor(s.DoorIndex, route);
                        yield return Glide(view.Token, view.WorldPos(s.Room), dt * 0.8f);
                        view.HighlightRoom(s.Room, route);
                        break;
                    case StepKind.PickKey:
                        view.HighlightRoom(s.Room, gold);
                        break;
                    case StepKind.Exit:
                        view.HighlightRoom(s.Room, gold);
                        break;
                }
                onStep?.Invoke(i);
                yield return new WaitForSeconds(s.Kind == StepKind.Move ? dt * 0.2f : dt);
            }
            running = null;
            onDone?.Invoke();
        }

        static IEnumerator Glide(Transform t, Vector3 to, float seconds)
        {
            Vector3 from = t.position;
            for (float e = 0; e < seconds; e += Time.deltaTime)
            {
                t.position = Vector3.Lerp(from, to, e / seconds);
                yield return null;
            }
            t.position = to;
        }
    }
}
