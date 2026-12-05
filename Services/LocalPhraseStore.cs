using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace ObjectDetectTrackApp.Services;

// Personal recognition only, not an authentication/security boundary.
internal sealed class LocalPhraseStore
{
    internal enum StoreState { Missing, Ready, Invalid }
    private const int Iterations=210000;
    internal string FilePath { get; }
    internal LocalPhraseStore(string directory) { FilePath=Path.Combine(directory,"personal-phrase.json"); }
    private sealed record Configuration(int Version,int Iterations,string Salt,string Hash);
    private Configuration? Read()
    {
        if(!File.Exists(FilePath)) return null;
        if(new FileInfo(FilePath).Length>4096) throw new InvalidDataException();
        var c=JsonSerializer.Deserialize<Configuration>(File.ReadAllText(FilePath));
        if(c==null || c.Version!=1 || c.Iterations!=Iterations ||
           Convert.FromBase64String(c.Salt).Length!=16 || Convert.FromBase64String(c.Hash).Length!=32)
            throw new InvalidDataException();
        return c;
    }
    internal StoreState State
    {
        get { try {return Read()==null ? StoreState.Missing : StoreState.Ready;} catch {return StoreState.Invalid;} }
    }
    internal bool Verify(string phrase)
    {
        if(string.IsNullOrEmpty(phrase) || phrase.Length>256) return false;
        byte[]? actual=null;
        try {
            var c=Read();if(c==null)return false;
            actual=Rfc2898DeriveBytes.Pbkdf2(phrase,Convert.FromBase64String(c.Salt),Iterations,HashAlgorithmName.SHA256,32);
            return CryptographicOperations.FixedTimeEquals(actual,Convert.FromBase64String(c.Hash));
        }
        catch {return false;}
        finally {if(actual!=null)CryptographicOperations.ZeroMemory(actual);}
    }
    internal void Save(string phrase,string confirmation,string current)
    {
        if(string.IsNullOrWhiteSpace(phrase) || phrase.Length<8 || phrase.Length>256 || phrase!=confirmation)
            throw new ArgumentException("Новая фраза: 8–256 символов; повтор должен совпадать.");
        var state=State;
        if(state==StoreState.Invalid)throw new InvalidOperationException("Локальная настройка повреждена или недоступна. Она не будет перезаписана.");
        if(state==StoreState.Ready && !Verify(current))throw new InvalidOperationException("Текущая фраза не подошла.");
        byte[] salt=RandomNumberGenerator.GetBytes(16);
        byte[] hash=Rfc2898DeriveBytes.Pbkdf2(phrase,salt,Iterations,HashAlgorithmName.SHA256,32);
        string temporary=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string json=JsonSerializer.Serialize(new Configuration(1,Iterations,Convert.ToBase64String(salt),Convert.ToBase64String(hash)));
            // CreateNew avoids accidentally replacing another file; rename commits a complete config.
            using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(stream)) {writer.Write(json);writer.Flush();stream.Flush(true);}
            File.Move(temporary,FilePath,overwrite:state==StoreState.Ready);
        }
        finally {
            CryptographicOperations.ZeroMemory(hash);CryptographicOperations.ZeroMemory(salt);
            try {if(File.Exists(temporary))File.Delete(temporary);} catch { }
        }
    }
}
