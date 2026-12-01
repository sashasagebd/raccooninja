using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>When a conversation is said (GameDesign §3 "The hub": lines picked by condition).</summary>
    public enum NpcMoment
    {
        /// <summary>The very first talk (once per save).</summary>
        FirstMeeting,
        /// <summary>The first talk after a run that ended in a death.</summary>
        AfterDeath,
        /// <summary>The first talk after a run that beat a boss (and then died).</summary>
        AfterBoss,
        /// <summary>The first talk after a won run.</summary>
        AfterWin,
        /// <summary>Everything else: these cycle in order.</summary>
        Tip,
    }

    /// <summary>One conversation: a few speech bubbles shown one after another (press Up for the next).</summary>
    [Serializable]
    public class NpcTalk
    {
        public NpcMoment when = NpcMoment.Tip;
        [TextArea(2, 4)] public List<string> bubbles = new();
    }

    /// <summary>
    /// A hub NPC: who it is, its placeholder look (or idle frames once there's art), and what it says. One asset per NPC
    /// in <c>Data/Resources/HubNpcs/</c>, matched to a <see cref="HubSlot"/> by <see cref="id"/>. Made by
    /// *Raccooninja ▸ Build Hub (Crown Nest)* (only if missing: edit the lines here freely).
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Hub NPC", fileName = "Npc_")]
    public class HubNpcDef : ScriptableObject
    {
        [Tooltip("Matches the HubSlot id and the save file's unlock id, e.g. \"BadgerSensei\".")]
        public string id = "";
        public string displayName = "";

        [Header("Look (placeholder until there's art)")]
        [Tooltip("Idle loop (2–4 frames, feet at the pivot). Empty = a placeholder built from shapes.")]
        public Sprite[] idleFrames = Array.Empty<Sprite>();
        [Min(0.5f)] public float idleFps = 3f;
        public Color bodyColor = new(0.5f, 0.5f, 0.5f);
        public Color accentColor = Color.white;
        [Tooltip("Placeholder size in units (width, height).")]
        public Vector2 size = new(1.2f, 1.6f);
        [Tooltip("Placeholder: a big bushy tail behind (squirrels).")]
        public bool bushyTail;
        [Tooltip("The art faces right; flip it to face left.")]
        public bool faceLeft;

        [Header("Talk")]
        public List<NpcTalk> talks = new();

        public List<NpcTalk> Of(NpcMoment m) => talks.FindAll(t => t != null && t.when == m && t.bubbles.Count > 0);
    }
}
