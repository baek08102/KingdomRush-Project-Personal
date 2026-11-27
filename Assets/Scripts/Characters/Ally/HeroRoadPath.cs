using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

internal sealed class HeroRoadPath
{
    private const int SamplesPerSpan = 8;

    private readonly GuardRallyRoad road;
    private readonly Vector2[] centerline;
    private readonly int[] sections;
    private readonly float[] distances;
    private readonly float[] exitCosts;

    public HeroRoadPath(GuardRallyRoad road, SplineComputer route)
    {
        this.road = road;
        int sampleCount = route != null && route.pointCount > 1 ? (route.pointCount - 1) * SamplesPerSpan + 1 : 0;
        centerline = new Vector2[sampleCount];
        sections = new int[sampleCount];
        distances = new float[sampleCount];
        exitCosts = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            centerline[i] = route.EvaluatePosition((double)i / (sampleCount - 1));
            if (i == 0) continue;

            bool connected = road.ContainsSegment(centerline[i - 1], centerline[i]);
            sections[i] = sections[i - 1] + (connected ? 0 : 1);
            distances[i] = distances[i - 1] + Vector2.Distance(centerline[i - 1], centerline[i]);
        }
    }

    public bool TryBuild(Vector2 start, Vector2 end, List<Vector2> waypoints)
    {
        waypoints.Clear();
        if (!road.Contains(start) || !road.Contains(end))
            return false;

        if (!road.ContainsSegment(start, end))
        {
            if (!TryFindCenterlineSpan(start, end, out int entry, out int exit))
                return false;

            int direction = entry <= exit ? 1 : -1;
            for (int i = entry; i != exit; i += direction)
                waypoints.Add(centerline[i]);
            waypoints.Add(centerline[exit]);
        }

        waypoints.Add(end);
        return true;
    }

    private bool TryFindCenterlineSpan(Vector2 start, Vector2 end, out int entry, out int exit)
    {
        entry = -1;
        exit = -1;
        float bestLength = float.PositiveInfinity;

        for (int i = 0; i < centerline.Length; i++)
        {
            exitCosts[i] = road.ContainsSegment(centerline[i], end)
                ? Vector2.Distance(centerline[i], end)
                : float.PositiveInfinity;
        }

        for (int i = 0; i < centerline.Length; i++)
        {
            if (!road.ContainsSegment(start, centerline[i])) continue;
            float entryLength = Vector2.Distance(start, centerline[i]);

            for (int j = 0; j < centerline.Length; j++)
            {
                if (sections[i] != sections[j]) continue;

                float length = entryLength + Mathf.Abs(distances[j] - distances[i]) + exitCosts[j];
                if (length >= bestLength) continue;

                bestLength = length;
                entry = i;
                exit = j;
            }
        }

        return entry >= 0;
    }
}
