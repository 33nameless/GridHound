using System;
using System.IO;
namespace ObjectDetectTrackApp.Services;
internal static class EasterEggVerifier
{
    private static readonly LocalPhraseStore Store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GridHound"));
    internal static LocalPhraseStore.StoreState State => Store.State;
    internal static bool Verify(string phrase) => Store.Verify(phrase);
    internal static void Save(string phrase,string confirmation,string current) => Store.Save(phrase,confirmation,current);
}
