using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace Tutorial.Building
{
    /// <summary>
    /// Liga as placas e marcas de chão do tutorial às tabelas de localização, com um LocalizeStringEvent
    /// em cada texto (como nos menus). A entrada é achada pelo texto em português que está na cena.
    ///
    /// <para>Usado pelo gerador da cena e pelo menu, que liga os textos da cena aberta sem gerar de novo.</para>
    /// </summary>
    public static class TutorialSceneTexts
    {
        private const string SourceLocale = "pt";

        // A placa ACHADOS E PERDIDOS usa a entrada que já existe nesta tabela.
        private static readonly string[] Tables = { TutorialText.Table, "MenuAndOptions" };

        [MenuItem("Tools/TCC/Tutorial/Ligar textos da cena à tabela de localização (cena aberta)", priority = 31)]
        private static void LocalizeOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.name != TutorialLauncher.SceneName)
            {
                EditorUtility.DisplayDialog("Textos do tutorial", $"Abra a cena {TutorialLauncher.SceneName} primeiro.", "Ok");
                return;
            }

            int count = LocalizeScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Tutorial: {count} textos ligados à tabela de localização.");
        }

        /// <summary>Liga todos os textos da cena que ainda não estão ligados. Devolve quantos ligou.</summary>
        public static int LocalizeScene(Scene scene)
        {
            Dictionary<string, (TableReference table, long id)> entries = ReadEntries();
            int count = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TextMeshPro text in root.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (text.GetComponent<LocalizeStringEvent>() != null) continue;

                    if (!entries.TryGetValue(text.text, out (TableReference table, long id) entry))
                    {
                        Debug.LogWarning($"Tutorial: \"{text.text}\" não está nas tabelas de localização.", text);
                        continue;
                    }

                    Fit(text);
                    Bind(text, entry.table, entry.id);
                    count++;
                }
            }

            return count;
        }

        private static Dictionary<string, (TableReference, long)> ReadEntries()
        {
            Dictionary<string, (TableReference, long)> entries = new();

            foreach (string name in Tables)
            {
                StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(name);
                if (collection == null || collection.GetTable(SourceLocale) is not StringTable table) continue;

                foreach (StringTableEntry entry in table.Values) entries.TryAdd(entry.LocalizedValue, (collection.TableCollectionNameReference, entry.KeyId));
            }

            return entries;
        }

        /// <summary>
        /// A tábua da placa foi feita na medida do texto em português: um texto mais comprido encolhe
        /// para caber nela. Marca de chão não tem tábua e encolhe para caber na largura que já tinha.
        /// </summary>
        private static void Fit(TextMeshPro text)
        {
            if (text.enableAutoSizing) return;

            text.ForceMeshUpdate();

            bool onFloor = Mathf.Abs(text.transform.forward.y) > 0.5f;
            float width = onFloor ? text.rectTransform.rect.width : text.textBounds.size.x + text.fontSize * 0.06f;
            float height = text.GetPreferredValues(text.text, Mathf.Infinity, Mathf.Infinity).y * 1.02f;

            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = text.fontSize * 0.4f;
            text.enableAutoSizing = true;
        }

        private static void Bind(TextMeshPro text, TableReference table, long id)
        {
            LocalizeStringEvent localize = text.gameObject.AddComponent<LocalizeStringEvent>();
            localize.StringReference.SetReference(table, id);

            UnityAction<string> setText = (UnityAction<string>)Delegate.CreateDelegate(
                typeof(UnityAction<string>), text, typeof(TMP_Text).GetProperty(nameof(TMP_Text.text))!.GetSetMethod());

            UnityEventTools.AddPersistentListener(localize.OnUpdateString, setText);
            localize.OnUpdateString.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);

            EditorUtility.SetDirty(text);
            EditorUtility.SetDirty(localize);
        }
    }
}
