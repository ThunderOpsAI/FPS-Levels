#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace VanguardBreach.Editor
{
    public sealed class OperatorAssetAuditEntry
    {
        public string PrefabId { get; set; }
        public string AssetPath { get; set; }
        public int MeshRendererCount { get; set; }
        public int SkinnedMeshRendererCount { get; set; }
        public int SkinnedTriangleCount { get; set; }
        public int SkinnedBoneCount { get; set; }
        public int MissingMaterialSlots { get; set; }
        public int LegacyShaderMaterials { get; set; }
        public bool HasAnimator { get; set; }
        public bool HasValidHumanoidAvatar { get; set; }
        public List<string> Warnings { get; } = new List<string>();
        public List<string> Errors { get; } = new List<string>();
        public List<string> BacklogNotes { get; } = new List<string>();
    }

    public sealed class OperatorAuditReport
    {
        public int PrefabsInspected { get; set; }
        public int ExpectedRosterCount { get; set; }
        public List<OperatorAssetAuditEntry> Entries { get; } = new List<OperatorAssetAuditEntry>();
        public List<string> MissingRosterSlots { get; } = new List<string>();

        public int TotalWarnings
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Entries.Count; i++)
                {
                    count += Entries[i].Warnings.Count;
                }
                return count;
            }
        }

        public int TotalErrors
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Entries.Count; i++)
                {
                    count += Entries[i].Errors.Count;
                }
                return count;
            }
        }

        public bool Passes => TotalErrors == 0;

        public string ToSummaryString()
        {
            var sb = new StringBuilder(512);
            sb.AppendLine($"[OperatorAssetAuditTool] Inspected {PrefabsInspected}/{ExpectedRosterCount} operator prefabs | Errors: {TotalErrors} | Warnings: {TotalWarnings} | Missing roster slots: {MissingRosterSlots.Count}");

            for (int i = 0; i < Entries.Count; i++)
            {
                OperatorAssetAuditEntry e = Entries[i];
                sb.AppendLine(
                    $"- {e.PrefabId}: MR={e.MeshRendererCount}, SMR={e.SkinnedMeshRendererCount}, " +
                    $"Tris={e.SkinnedTriangleCount}, Bones={e.SkinnedBoneCount}, " +
                    $"MissingMats={e.MissingMaterialSlots}, LegacyShaders={e.LegacyShaderMaterials}, " +
                    $"Humanoid={(e.HasValidHumanoidAvatar ? "YES" : "NO")}");

                for (int w = 0; w < e.Warnings.Count; w++)
                {
                    sb.AppendLine($"    [WARN] {e.Warnings[w]}");
                }
                for (int er = 0; er < e.Errors.Count; er++)
                {
                    sb.AppendLine($"    [ERROR] {e.Errors[er]}");
                }
                for (int b = 0; b < e.BacklogNotes.Count; b++)
                {
                    sb.AppendLine($"    [BACKLOG] {e.BacklogNotes[b]}");
                }
            }

            if (MissingRosterSlots.Count > 0)
            {
                sb.AppendLine($"Missing roster prefabs: {string.Join(", ", MissingRosterSlots)}");
            }

            return sb.ToString().TrimEnd();
        }

        public string ToMarkdownReport()
        {
            var sb = new StringBuilder(768);
            sb.AppendLine("# Operator Asset Audit Report");
            sb.AppendLine();
            sb.AppendLine($"- Prefabs inspected: **{PrefabsInspected} / {ExpectedRosterCount}**");
            sb.AppendLine($"- Errors: **{TotalErrors}**");
            sb.AppendLine($"- Warnings: **{TotalWarnings}**");
            sb.AppendLine($"- Missing roster slots: **{MissingRosterSlots.Count}**");
            sb.AppendLine();
            sb.AppendLine("| Prefab ID | MR | SMR | Tris | Bones | Missing Mats | Legacy Shaders | Humanoid | Notes |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|:---:|---|");

            for (int i = 0; i < Entries.Count; i++)
            {
                OperatorAssetAuditEntry e = Entries[i];
                var notes = new List<string>();
                notes.AddRange(e.Errors);
                notes.AddRange(e.Warnings);
                notes.AddRange(e.BacklogNotes);
                string noteText = notes.Count > 0 ? string.Join("; ", notes) : "OK";

                sb.AppendLine(
                    $"| `{e.PrefabId}` | {e.MeshRendererCount} | {e.SkinnedMeshRendererCount} | " +
                    $"{e.SkinnedTriangleCount} | {e.SkinnedBoneCount} | {e.MissingMaterialSlots} | " +
                    $"{e.LegacyShaderMaterials} | {(e.HasValidHumanoidAvatar ? "Yes" : "No")} | {noteText} |");
            }

            if (MissingRosterSlots.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## Missing Roster Prefabs");
                for (int i = 0; i < MissingRosterSlots.Count; i++)
                {
                    sb.AppendLine($"- `{MissingRosterSlots[i]}`");
                }
            }

            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>
    /// Audits all operator prefabs under Assets/Resources/Operators/ for renderer counts,
    /// SkinnedMeshRenderer triangle/bone budgets, missing materials, legacy Standard shaders,
    /// Humanoid avatar validity, and known backlog items.
    /// </summary>
    public static class OperatorAssetAuditTool
    {
        public const string OperatorsFolder = "Assets/Resources/Operators";

        /// <summary>
        /// Expected 10-slot operator roster (concept slots 00-09).
        /// </summary>
        public static readonly string[] ExpectedRosterIds =
        {
            "op_phantom",
            "op_vanguard",
            "op_aegis",
            "op_pulse",
            "op_marksman",
            "op_breacher",
            "op_infiltrator",
            "op_arctic",
            "op_proxy",
            "op_commander"
        };

        private static readonly Dictionary<string, string> KnownBacklogNotes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "op_aegis", "Skull balaclava flagged for pre-release revision (see docs/ASSET_STATUS.md)." },
                { "op_proxy", "Slot 08 Proxy prefab imported; catalog slot rename from Urban Mercenary pending." }
            };

        [MenuItem("Tools/Vanguard/Audit Operator Assets")]
        public static void RunAuditMenu()
        {
            OperatorAuditReport report = RunAudit();
            string summary = report.ToSummaryString();

            if (report.TotalErrors > 0)
            {
                Debug.LogError(summary);
            }
            else if (report.TotalWarnings > 0 || report.MissingRosterSlots.Count > 0)
            {
                Debug.LogWarning(summary);
            }
            else
            {
                Debug.Log(summary);
            }
        }

        public static OperatorAuditReport RunAudit()
        {
            var report = new OperatorAuditReport
            {
                ExpectedRosterCount = ExpectedRosterIds.Length
            };

            var foundIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!AssetDatabase.IsValidFolder(OperatorsFolder))
            {
                for (int i = 0; i < ExpectedRosterIds.Length; i++)
                {
                    report.MissingRosterSlots.Add(ExpectedRosterIds[i]);
                }
                return report;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { OperatorsFolder });
            Array.Sort(guids, StringComparer.Ordinal);

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                OperatorAssetAuditEntry entry = InspectPrefab(prefab, path);
                report.Entries.Add(entry);
                foundIds.Add(entry.PrefabId);
            }

            report.PrefabsInspected = report.Entries.Count;

            for (int i = 0; i < ExpectedRosterIds.Length; i++)
            {
                string id = ExpectedRosterIds[i];
                if (!foundIds.Contains(id))
                {
                    report.MissingRosterSlots.Add(id);
                }
            }

            return report;
        }

        public static OperatorAssetAuditEntry InspectPrefab(GameObject prefab, string assetPath = "")
        {
            var entry = new OperatorAssetAuditEntry
            {
                PrefabId = prefab != null ? prefab.name : "<null>",
                AssetPath = assetPath ?? string.Empty
            };

            if (prefab == null)
            {
                entry.Errors.Add("Prefab asset is null.");
                return entry;
            }

            MeshRenderer[] meshRenderers = prefab.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
            SkinnedMeshRenderer[] skinnedRenderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);

            entry.MeshRendererCount = meshRenderers.Length;
            entry.SkinnedMeshRendererCount = skinnedRenderers.Length;

            for (int i = 0; i < meshRenderers.Length; i++)
            {
                InspectMaterials(meshRenderers[i].sharedMaterials, entry, meshRenderers[i].name);
            }

            int totalTris = 0;
            int totalBones = 0;
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                SkinnedMeshRenderer smr = skinnedRenderers[i];
                if (smr.sharedMesh != null)
                {
                    totalTris += CountTriangles(smr.sharedMesh);
                }
                else
                {
                    entry.Warnings.Add($"SkinnedMeshRenderer '{smr.name}' has null sharedMesh.");
                }

                if (smr.bones != null)
                {
                    totalBones += smr.bones.Length;
                }

                InspectMaterials(smr.sharedMaterials, entry, smr.name);
            }

            entry.SkinnedTriangleCount = totalTris;
            entry.SkinnedBoneCount = totalBones;

            Animator animator = prefab.GetComponentInChildren<Animator>(includeInactive: true);
            entry.HasAnimator = animator != null;
            if (animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman)
            {
                entry.HasValidHumanoidAvatar = true;
            }
            else if (animator == null)
            {
                entry.Warnings.Add("Missing Animator component.");
            }
            else if (animator.avatar == null)
            {
                entry.Errors.Add("Animator has null Avatar.");
            }
            else if (!animator.avatar.isValid)
            {
                entry.Errors.Add("Animator Avatar is invalid.");
            }
            else if (!animator.avatar.isHuman)
            {
                entry.Warnings.Add("Animator Avatar is not Humanoid.");
            }

            if (KnownBacklogNotes.TryGetValue(entry.PrefabId, out string note))
            {
                entry.BacklogNotes.Add(note);
            }

            return entry;
        }

        private static void InspectMaterials(Material[] materials, OperatorAssetAuditEntry entry, string rendererName)
        {
            if (materials == null || materials.Length == 0)
            {
                entry.MissingMaterialSlots++;
                entry.Errors.Add($"Renderer '{rendererName}' has no materials assigned.");
                return;
            }

            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (mat == null)
                {
                    entry.MissingMaterialSlots++;
                    entry.Errors.Add($"Renderer '{rendererName}' slot {i} has a missing material.");
                    continue;
                }

                if (mat.shader == null)
                {
                    entry.LegacyShaderMaterials++;
                    entry.Errors.Add($"Material '{mat.name}' on '{rendererName}' has a null shader.");
                    continue;
                }

                string shaderName = mat.shader.name ?? string.Empty;
                if (IsLegacyOrIncompatibleShader(shaderName))
                {
                    entry.LegacyShaderMaterials++;
                    entry.Errors.Add($"Material '{mat.name}' on '{rendererName}' uses legacy shader '{shaderName}'.");
                }
            }
        }

        public static bool IsLegacyOrIncompatibleShader(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName))
            {
                return true;
            }

            return string.Equals(shaderName, "Standard", StringComparison.Ordinal) ||
                   shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal);
        }

        private static int CountTriangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            int totalIndices = 0;
            int subMeshes = mesh.subMeshCount;
            for (int i = 0; i < subMeshes; i++)
            {
                totalIndices += (int)mesh.GetIndexCount(i);
            }

            return totalIndices / 3;
        }
    }
}
#endif
