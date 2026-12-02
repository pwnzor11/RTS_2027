// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Llm;

/// <summary>S56 A-09: every player-visible string of the build-plan feature, in one place. <c>title</c> is <c>OpenerDef.Title</c>
/// (a short phrase such as "a fast expansion").</summary>
public static class PlanText
{
    /// <summary>Chat line when the commander's first plan command is sent: "&lt;name&gt; opens with &lt;title&gt;."</summary>
    public static string Opens(string name, string title) => $"{name} opens with {title}.";

    /// <summary>Chat line when the commander's re-pick command is sent: "&lt;name&gt; switches to &lt;title&gt;."</summary>
    public static string Switches(string name, string title) => $"{name} switches to {title}.";
}
