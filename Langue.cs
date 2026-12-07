// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;

namespace ImageShackClient;

// French or English, like the website (IS.t(fr, en)). The choice is saved; without
// one, the Windows language decides: French for a French Windows, English otherwise.
public static class L
{
    public static string Code { get; private set; } = "fr";
    public static bool En => Code == "en";
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(En ? "en-US" : "fr-FR");

    public static string T(string fr, string en) => En ? en : fr;

    public static void Choisir(string? code)
    {
        Code = code == "en" || code == "fr" ? code
            : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" ? "fr" : "en";
    }
}
