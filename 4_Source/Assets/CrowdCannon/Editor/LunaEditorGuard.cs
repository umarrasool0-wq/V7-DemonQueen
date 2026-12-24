using System;
using UnityEditor;
using UnityEngine;

namespace CrowdCannon.EditorTools
{
    /// <summary>
    /// Luna 6.4.0's editor DLL is built against Unity 6. In Unity 2022.3 its Project and Hierarchy
    /// window callbacks throw a TypeLoadException (UnityEngine.PhysicsMaterial) every time those
    /// windows redraw, which fills the Console and stutters the Editor, in Play mode too. This wraps
    /// Luna's callbacks: the first one that fails is switched off, with one warning, instead of
    /// throwing on every redraw. Nothing else in Luna is touched. Delete this file to undo it.
    /// </summary>
    [InitializeOnLoad]
    static class LunaEditorGuard
    {
        static bool warned;

        static LunaEditorGuard()
        {
            // Luna may register before or after this runs, so wrap now, after the first editor update, and on Play.
            Wrap();
            EditorApplication.delayCall += Wrap;
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode) Wrap(); };
        }

        static void Wrap()
        {
            EditorApplication.projectWindowItemOnGUI = WrapProject(EditorApplication.projectWindowItemOnGUI);
            EditorApplication.hierarchyWindowItemOnGUI = WrapHierarchy(EditorApplication.hierarchyWindowItemOnGUI);
            WrapEditorHeader();
        }

        /// <summary>Luna also draws into every Inspector header (Editor.finishedDefaultHeaderGUI), which throws the same way.</summary>
        static void WrapEditorHeader()
        {
            System.Reflection.FieldInfo field = typeof(Editor).GetField("finishedDefaultHeaderGUI",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field == null || field.FieldType != typeof(Action<Editor>)) return;
            Action<Editor> cb = field.GetValue(null) as Action<Editor>;
            if (cb == null) return;
            Action<Editor> result = null;
            foreach (Delegate d in cb.GetInvocationList())
            {
                Action<Editor> item = (Action<Editor>)d;
                if (!IsLuna(d)) { result += item; continue; }
                bool off = false;
                result += editor =>
                {
                    if (off) return;
                    try { item(editor); }
                    catch (TypeLoadException e) { off = true; Warn(e); }
                    catch (MissingMethodException e) { off = true; Warn(e); }
                    catch (MissingFieldException e) { off = true; Warn(e); }
                };
            }
            field.SetValue(null, result);
        }

        static bool IsLuna(Delegate d)
        {
            if (d == null || d.Method == null || d.Method.DeclaringType == null) return false;
            System.Reflection.Assembly asm = d.Method.DeclaringType.Assembly;
            string loc = asm.IsDynamic ? "" : asm.Location ?? "";
            return asm.GetName().Name == "EditorScripts" || loc.Contains("/6.4.0/") || loc.Contains("Luna");
        }

        static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning("[CrowdCannon] A Luna editor callback failed on Unity 2022.3 (" + e.GetType().Name + ") and was switched off so it stops "
                + "throwing on every redraw. Luna's builds are not affected. See LunaEditorGuard.cs.");
        }

        static EditorApplication.ProjectWindowItemCallback WrapProject(EditorApplication.ProjectWindowItemCallback cb)
        {
            if (cb == null) return null;
            EditorApplication.ProjectWindowItemCallback result = null;
            foreach (Delegate d in cb.GetInvocationList())
            {
                EditorApplication.ProjectWindowItemCallback item = (EditorApplication.ProjectWindowItemCallback)d;
                if (!IsLuna(d)) { result += item; continue; }
                bool off = false;
                result += (guid, rect) =>
                {
                    if (off) return;
                    try { item(guid, rect); }
                    catch (TypeLoadException e) { off = true; Warn(e); }
                    catch (MissingMethodException e) { off = true; Warn(e); }
                    catch (MissingFieldException e) { off = true; Warn(e); }
                };
            }
            return result;
        }

        static EditorApplication.HierarchyWindowItemCallback WrapHierarchy(EditorApplication.HierarchyWindowItemCallback cb)
        {
            if (cb == null) return null;
            EditorApplication.HierarchyWindowItemCallback result = null;
            foreach (Delegate d in cb.GetInvocationList())
            {
                EditorApplication.HierarchyWindowItemCallback item = (EditorApplication.HierarchyWindowItemCallback)d;
                if (!IsLuna(d)) { result += item; continue; }
                bool off = false;
                result += (id, rect) =>
                {
                    if (off) return;
                    try { item(id, rect); }
                    catch (TypeLoadException e) { off = true; Warn(e); }
                    catch (MissingMethodException e) { off = true; Warn(e); }
                    catch (MissingFieldException e) { off = true; Warn(e); }
                };
            }
            return result;
        }
    }
}
