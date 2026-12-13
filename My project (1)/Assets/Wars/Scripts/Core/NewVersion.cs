using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Wars
{
    /// <summary>
    /// The Windows game can't update itself. When it starts, it asks the website if there is a newer version, and the start screen
    /// then shows a button. Without internet nothing happens. The web page is always the newest one, so there it doesn't ask.
    /// </summary>
    public class NewVersion : MonoBehaviour
    {
        private const string Site = "https://flagwarsempire.pages.dev/";

        /// <summary>The number of a newer version, such as "1.3". Null when this one is the newest.</summary>
        public static string Number { get; private set; }

        private IEnumerator Start()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) yield break;
            using var ask = UnityWebRequest.Get(Site + "version.txt");
            ask.timeout = 15;
            yield return ask.SendWebRequest();
            if (ask.result != UnityWebRequest.Result.Success || !Version.TryParse(ask.downloadHandler.text.Trim(), out var newest)) yield break;
            if (Version.TryParse(Application.version, out var mine) && newest > mine) Number = newest.ToString(newest.Build > 0 ? 3 : 2);
        }

        public static void OpenSite() => Application.OpenURL(Site);
    }
}
