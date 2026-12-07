using System.Text.Json;
using ObjectDetectTrackApp.Services;
int count=0;
string root=Path.Combine(Path.GetTempPath(),"GridHound-phrase-tests-"+Guid.NewGuid().ToString("N"));
void Check(bool x){if(!x)throw new Exception("Assertion failed");}
void Test(string name,Action<LocalPhraseStore> action){var s=new LocalPhraseStore(Path.Combine(root,Guid.NewGuid().ToString("N")));action(s);Console.WriteLine("PASS "+name);count++;}
void Refuses(Action action){bool refused=false;try{action();}catch{refused=true;}Check(refused);}
try {
 Test("Missing config does not create file or verify",s=>{Check(s.State==LocalPhraseStore.StoreState.Missing&&!s.Verify("sample phrase"));Check(!File.Exists(s.FilePath));});
 Test("Create and reopen config",s=>{s.Save("sample phrase","sample phrase","");Check(s.State==LocalPhraseStore.StoreState.Ready);Check(new LocalPhraseStore(Path.GetDirectoryName(s.FilePath)!).Verify("sample phrase"));});
 Test("Wrong phrase and case differ",s=>{s.Save("sample phrase","sample phrase","");Check(!s.Verify("Sample phrase")&&!s.Verify("wrong phrase"));});
 Test("Unicode preserved exactly",s=>{s.Save("Пример фразы 143","Пример фразы 143","");Check(s.Verify("Пример фразы 143")&&!s.Verify("Пример фразы 143 "));});
 Test("No trimming of valid phrases",s=>{s.Save("  sample phrase  ","  sample phrase  ","");Check(s.Verify("  sample phrase  ")&&!s.Verify("sample phrase"));});
 Test("No plaintext in stored JSON",s=>{s.Save("sample phrase","sample phrase","");string j=File.ReadAllText(s.FilePath);Check(!j.Contains("sample phrase")&&j.Contains("Salt")&&j.Contains("Hash"));});
 Test("Confirmation and length guard before file creation",s=>{Refuses(()=>s.Save("short","short",""));Refuses(()=>s.Save("sample phrase","different",""));Refuses(()=>s.Save(new string('x',257),new string('x',257),""));Refuses(()=>s.Save(new string(' ',10),new string(' ',10),""));Check(!File.Exists(s.FilePath));});
 Test("Change requires old phrase and preserves file on refusal",s=>{s.Save("sample phrase","sample phrase","");string original=File.ReadAllText(s.FilePath);Refuses(()=>s.Save("new sample phrase","new sample phrase","bad"));Check(File.ReadAllText(s.FilePath)==original&&s.Verify("sample phrase"));});
 Test("Valid change invalidates old phrase",s=>{s.Save("sample phrase","sample phrase","");s.Save("new sample phrase","new sample phrase","sample phrase");Check(s.Verify("new sample phrase")&&!s.Verify("sample phrase"));});
 Test("Fresh random salt for same phrase",s=>{s.Save("sample phrase","sample phrase","");string a=File.ReadAllText(s.FilePath);s.Save("sample phrase","sample phrase","sample phrase");Check(a!=File.ReadAllText(s.FilePath));});
 Test("Corrupt file fails closed and cannot be silently overwritten",s=>{Directory.CreateDirectory(Path.GetDirectoryName(s.FilePath)!);File.WriteAllText(s.FilePath,"broken");Check(s.State==LocalPhraseStore.StoreState.Invalid&&!s.Verify("sample phrase"));Refuses(()=>s.Save("sample phrase","sample phrase",""));Check(File.ReadAllText(s.FilePath)=="broken");});
 Test("Excessive iteration count rejected without deriving",s=>{Directory.CreateDirectory(Path.GetDirectoryName(s.FilePath)!);File.WriteAllText(s.FilePath,JsonSerializer.Serialize(new{Version=1,Iterations=int.MaxValue,Salt=Convert.ToBase64String(new byte[16]),Hash=Convert.ToBase64String(new byte[32])}));Check(s.State==LocalPhraseStore.StoreState.Invalid&&!s.Verify("sample phrase"));});
 Test("Invalid salt and hash rejected",s=>{Directory.CreateDirectory(Path.GetDirectoryName(s.FilePath)!);File.WriteAllText(s.FilePath,JsonSerializer.Serialize(new{Version=1,Iterations=210000,Salt="!bad!",Hash="!bad!"}));Check(s.State==LocalPhraseStore.StoreState.Invalid);});
 Test("Oversize config rejected",s=>{Directory.CreateDirectory(Path.GetDirectoryName(s.FilePath)!);File.WriteAllText(s.FilePath,new string('x',4097));Check(s.State==LocalPhraseStore.StoreState.Invalid);});
 Test("No leftover temporary file after saving",s=>{s.Save("sample phrase","sample phrase","");Check(Directory.GetFiles(Path.GetDirectoryName(s.FilePath)!).Length==1);});
 Test("Empty and excessive verification input refused",s=>{s.Save("sample phrase","sample phrase","");Check(!s.Verify("")&&!s.Verify(new string('x',257)));});
 Test("Failed directory write cannot replace original config",s=>{string parent=Path.GetDirectoryName(s.FilePath)!;Directory.CreateDirectory(Path.GetDirectoryName(parent)!);File.WriteAllText(parent,"marker");Refuses(()=>s.Save("sample phrase","sample phrase",""));Check(File.ReadAllText(parent)=="marker"&&!File.Exists(s.FilePath));});
 Console.WriteLine($"TOTAL {count}/{count} PASS");
} finally {if(Directory.Exists(root))Directory.Delete(root,true);}
