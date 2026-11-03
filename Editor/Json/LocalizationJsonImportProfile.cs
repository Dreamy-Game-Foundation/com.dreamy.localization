using System;
using System.Collections.Generic;
using UnityEngine;
namespace Dreamy.Localization.Editor.Json
{
    [CreateAssetMenu(menuName = "Dreamy/Localization/JSON Import Profile")]
    public sealed class LocalizationJsonImportProfile : ScriptableObject
    {
        public string SourceLocale = "en";
        public string FallbackLocale = "en";
        public string Table = "Game";
        public string OutputDirectory = "Assets/Localization/Generated";
        public List<TextAsset> LocaleFiles = new();
        public List<string> SmartKeys = new();
    }
}
