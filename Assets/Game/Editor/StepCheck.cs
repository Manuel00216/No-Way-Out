using System;
using System.Collections.Generic;
using System.Linq;
using HollowHalls;
using UnityEngine;

// Used by the level play checks: the on-screen to-do list must always match the level's progress,
// with one to four steps and something left to do until the task is finished.
public static class StepCheck
{
    static readonly List<(string text, bool done)> List = new List<(string text, bool done)>();
    static readonly HashSet<string> Seen = new HashSet<string>();

    public static void Verify()
    {
        var game = LevelOneGame.Instance;
        if (!Application.isPlaying || game == null || !game.Ready) return;
        int level = game.LevelNumber, task = game.TaskIndex;
        var title = game.CurrentSteps(List);
        string where = "Level " + level + " task " + (task + 1);
        if (title == null)
        {
            if (task < 4 + level * 2) throw new Exception(where + " has no to-do list");
            return;
        }
        if (List.Count < 1 || List.Count > 4) throw new Exception(where + " shows " + List.Count + " steps");
        if (List.All(step => step.done)) throw new Exception(where + " ticked every step without finishing");
        if (Seen.Add(where + title)) Debug.Log("[Steps] " + where + ": " + title + " (" + List.Count + " steps)");
    }
}
