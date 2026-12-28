using System;
using System.IO;
using System.Text;
using System.Net;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
partial class Notes {
 public class LinkInfo {public string login,token,password,sha,stamp,repo;}
 public class Remote {public string sha,api,login,repo;public Bundle data;}
 LinkInfo link;
 Button syncButton=new Button{Width=215,Height=30,Top=2};
 Timer syncTimer=new Timer{Interval=1000};
 DateTime checkAt=DateTime.MaxValue,lastCheck=DateTime.MinValue;
 bool syncing,applying,conflict,queued,closingSync,autoReady;
 int generation;
 string LinkFile{get{return Path.Combine(folder,"github.sync");}}
 string PendingText(){return Loc("Pendente","Pendiente","Zain","Pendent");}
 string SyncedText(){return Loc("Sincronizado","Sincronizado","Sinkronizatuta","Sincronitzat");}
 string ReviewText(){return Loc("Revisar cambios","Revisar cambios","Berrikusi aldaketak","Revisa els canvis");}
 string SyncText(){return Loc("Sincronizar todo","Sincronizar todo","Sinkronizatu dena","Sincronitza-ho tot");}
 void Badge(string s){syncButton.Text="GitHub  ·  "+s;}
 bool WaitForSync(){
  if(!autoReady||link==null||conflict||!queued||closingSync)return false;
  closingSync=true;
  BeginInvoke(new Action(async ()=>{
   int rev=generation;
   for(int i=0;i<40&&syncing;i++)await Task.Delay(100);
   if(IsDisposed)return;
   if(!syncing&&queued&&!conflict&&rev==generation)SyncNow(false);
   for(int i=0;i<60&&syncing;i++)await Task.Delay(100);
   if(IsDisposed)return;
   if(rev==generation&&!g.IsCurrentCellInEditMode)Close();
   else closingSync=false;
  }));
  return true;
 }
 void StartSync(){
  autoReady=true;
  try{if(File.Exists(LinkFile)){
   var raw=ProtectedData.Unprotect(File.ReadAllBytes(LinkFile),null,DataProtectionScope.CurrentUser);
   link=json.Deserialize<LinkInfo>(Encoding.UTF8.GetString(vault.Open(raw)));
  }}catch{link=null;}
  Badge(link==null?Loc("Conectar","Conectar","Konektatu","Connecta"):PendingText());
  syncTimer.Tick+=(o,e)=>{if(link!=null&&!syncing&&!conflict&&DateTime.UtcNow>=checkAt&&Enabled&&Visible&&WindowState!=FormWindowState.Minimized&&!g.IsCurrentCellInEditMode&&!dirty)SyncNow(false);};
  Activated+=(o,e)=>{if(link!=null&&!syncing&&DateTime.UtcNow>lastCheck.AddSeconds(5))checkAt=DateTime.UtcNow.AddSeconds(1);};
  syncTimer.Start();checkAt=DateTime.UtcNow.AddSeconds(1);
  FormClosed+=(o,e)=>syncTimer.Dispose();
 }
 void StoreLink(){
  var raw=vault.Seal(Encoding.UTF8.GetBytes(json.Serialize(link)));
  AtomicBytes(LinkFile,ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser));
 }
 void ModifiedCloud(){
  if(applying||!autoReady)return;
  generation++;if(link==null)return;
  queued=true;checkAt=DateTime.UtcNow.AddSeconds(3);
  if(!conflict)Badge(PendingText());
 }
 void SyncPanel(){
  if(syncing||!Flush())return;
  using(var f=new Form{Text="GitHub · Cuaderno-Data",ClientSize=new Size(500,385),Font=Font,BackColor=BackColor,ForeColor=ink,Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent}){
   bool setup=link==null;
   var info=new Label{Left=18,Top=14,Width=464,Height=88,Text=setup?
    Loc("Usa o repositorio privado Cuaderno-Data e o mesmo contrasinal de sincronización do móbil. O token precisa Contents: Read and write.",
    "Usa el repositorio privado Cuaderno-Data y la misma contraseña de sincronización del móvil. El token necesita Contents: Read and write.",
    "Erabili Cuaderno-Data biltegi pribatua eta mugikorreko sinkronizazio-pasahitz bera. Tokenak Contents: Read and write behar du.",
    "Fes servir el repositori privat Cuaderno-Data i la mateixa contrasenya de sincronització del mòbil. El testimoni necessita Contents: Read and write."):
    link.login+"/Cuaderno-Data\n\n"+Loc("Sincronización automática activada","Sincronización automática activada","Sinkronizazio automatikoa aktibatuta","Sincronització automàtica activada")};
   var token=new TextBox{Left=18,Top=128,Width=464,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink};
   var key=new TextBox{Left=18,Top=195,Width=464,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink};
   var again=new TextBox{Left=18,Top=259,Width=464,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink};
   var ok=new Button{Text=setup?Loc("Conectar","Conectar","Konektatu","Connecta"):SyncText(),Left=302,Top=326,Width=180,Height=40,Tag=true};
   var cancel=new Button{Text=T("Cancelar"),Left=169,Top=326,Width=124,Height=40,DialogResult=DialogResult.Cancel};
   f.Controls.AddRange(new Control[]{info,ok,cancel});
   if(setup){
    f.Controls.AddRange(new Control[]{new Label{Left=18,Top=101,Width=460,Text="Token · GitHub"},token,
     new Label{Left=18,Top=169,Width=460,Text=Loc("Contrasinal","Contraseña","Pasahitza","Contrasenya")+" · 12+"},key,
     new Label{Left=18,Top=233,Width=460,Text=Loc("Repite o contrasinal","Repite la contraseña","Idatzi berriro pasahitza","Repeteix la contrasenya")},again});
    f.ActiveControl=token;
   }else{
    var unlink=new Button{Text=Loc("Desconectar","Desconectar","Deskonektatu","Desconnecta"),Tag="red",Left=18,Top=326,Width=143,Height=40,DialogResult=DialogResult.Abort};
    f.Controls.Add(unlink);
    f.Controls.Add(new Label{Left=18,Top=110,Width=464,Height=150,Text=syncButton.Text+"\n\n"+Loc("Se hai cambios nos dous dispositivos, escolle que copia conservar.","Si hay cambios en ambos dispositivos, elige qué copia conservar.","Bi gailuetan aldaketak badaude, aukeratu zer kopia gorde.","Si hi ha canvis als dos dispositius, tria quina còpia vols conservar.")});
   }
   ok.Click+=(o,e)=>{
    if(setup&&(token.Text.Trim().Length<8||key.Text.Length<12||key.Text!=again.Text)){info.Text=T("Revisar")+" · Token / "+Loc("Contrasinal","Contraseña","Pasahitza","Contrasenya")+" (12+)";return;}
    f.DialogResult=DialogResult.OK;
   };
   f.CancelButton=cancel;f.AcceptButton=ok;StyleButtons(f);TitleColor(f);
   var action=f.ShowDialog(this);
   if(action==DialogResult.Abort){
    try{File.Delete(LinkFile);link=null;conflict=queued=false;Badge(Loc("Conectar","Conectar","Konektatu","Connecta"));}catch{Notice(T("Revisar"));}
    return;
   }
   if(action!=DialogResult.OK)return;
   if(setup)link=new LinkInfo{token=token.Text.Trim(),password=key.Text,sha=""};
   token.Clear();key.Clear();again.Clear();SyncNow(true);
  }
 }
 static JavaScriptSerializer ApiJson(){return new JavaScriptSerializer{MaxJsonLength=67108864};}
 static byte[] Api(string route,string token,string body=null,bool raw=false){
  var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/"+route);
  req.UserAgent="Iria-Windows/1.47";req.Timeout=20000;req.ReadWriteTimeout=20000;req.AllowAutoRedirect=false;
  req.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
  req.Accept=raw?"application/vnd.github.raw+json":"application/vnd.github+json";
  if(body!=null){req.Method="PUT";var b=Encoding.UTF8.GetBytes(body);req.ContentType="application/json";req.ContentLength=b.Length;using(var stream=req.GetRequestStream())stream.Write(b,0,b.Length);}
  using(var response=(HttpWebResponse)req.GetResponse())using(var stream=response.GetResponseStream())using(var data=new MemoryStream()){
   if((int)response.StatusCode>=300)throw new IOException();
   int n;byte[] block=new byte[32768];
   while((n=stream.Read(block,0,block.Length))>0){if(data.Length+n>32000000)throw new IOException();data.Write(block,0,n);}
   return data.ToArray();
  }
 }
 static Dictionary<string,object> Request(string route,string token,string body=null){
  return ApiJson().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(Api(route,token,body)));
 }
 static void CheckSha(string sha){if(!System.Text.RegularExpressions.Regex.IsMatch(sha??"","^[0-9a-f]{40,64}$"))throw new InvalidDataException();}
 static Remote Inspect(LinkInfo cfg){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var user=Request("user",cfg.token);string login=(string)user["login"];
  if(!System.Text.RegularExpressions.Regex.IsMatch(login,"^[a-zA-Z0-9-]+$"))throw new InvalidDataException();
  var repo=Request("repos/"+login+"/Cuaderno-Data",cfg.token);
  string id=repo["id"].ToString();
  if(!(bool)repo["private"]||(bool)repo["fork"]||!String.Equals((string)repo["full_name"],login+"/Cuaderno-Data",StringComparison.OrdinalIgnoreCase)||
   ((Dictionary<string,object>)repo["owner"])["id"].ToString()!=user["id"].ToString()||cfg.repo!=null&&id!=cfg.repo)throw new InvalidDataException();
  var result=new Remote{login=login,repo=id,api="repositories/"+id,sha=""};
  Dictionary<string,object> meta;
  try{meta=Request(result.api+"/contents/cuaderno.curuxa",cfg.token);}
  catch(WebException ex){
   var response=ex.Response as HttpWebResponse;
   if(response==null||response.StatusCode!=HttpStatusCode.NotFound||!String.IsNullOrEmpty(cfg.sha))throw;
   response.Dispose();return result;
  }
  result.sha=(string)meta["sha"];CheckSha(result.sha);
  if(result.sha==cfg.sha)return result;
  byte[] bytes=(string)meta["encoding"]=="base64"?Convert.FromBase64String((string)meta["content"]):Api(result.api+"/git/blobs/"+result.sha,cfg.token,null,true);
  using(var key=new Moucho(cfg.password,bytes)){
   result.data=ApiJson().Deserialize<Bundle>(new UTF8Encoding(false,true).GetString(key.Open(bytes)));
   VerifyBundle(result.data);
  }
  return result;
 }
 static string Upload(LinkInfo cfg,Remote remote,Bundle local){
  VerifyBundle(local);
  byte[] data=Encoding.UTF8.GetBytes(ApiJson().Serialize(local));
  if(data.Length>19999948)throw new InvalidDataException();
  using(var key=new Moucho(cfg.password,null)){
   var change=new Dictionary<string,string>{{"message","Iria"},{"content",Convert.ToBase64String(key.Seal(data))}};
   if(remote.sha!="")change.Add("sha",remote.sha);
   var answer=Request(remote.api+"/contents/cuaderno.curuxa",cfg.token,ApiJson().Serialize(change));
   string sha=(string)((Dictionary<string,object>)answer["content"])["sha"];CheckSha(sha);return sha;
  }
 }
 string Stamp(){
  var files=ActiveFiles().Concat(new[]{Path.Combine(folder,AgendaName),Path.Combine(folder,AlarmFile)}).Where(File.Exists).OrderBy(f=>f).ToArray();
  var stamp=new StringBuilder(codes[language]+"/"+themeCodes[mode.SelectedIndex]);
  foreach(var file in files)stamp.Append(Path.GetFileName(file)).Append(Convert.ToBase64String(HashData(File.ReadAllBytes(file))));
  return Convert.ToBase64String(HashData(Encoding.UTF8.GetBytes(stamp.ToString())));
 }
 bool Resolve(Remote remote){
  if(Ask(Loc("Hai dúas copias. Queres usar a de GitHub e gardar a local en Anteriores?","Hay dos copias. ¿Usar la de GitHub y guardar la local en Anteriores?","Bi kopia daude. GitHubekoa erabili eta tokikoa Anteriores karpetan gorde?","Hi ha dues còpies. Vols fer servir la de GitHub i desar la local a Anteriores?"),"Cuaderno-Data"))return true;
  if(!Ask(Loc("Substituír o caderno de GitHub polo deste equipo?","¿Sustituir el cuaderno de GitHub por el de este equipo?","GitHubeko koadernoa ordenagailu honetakoarekin ordeztu?","Vols substituir el quadern de GitHub pel d’aquest equip?"),"Cuaderno-Data"))throw new OperationCanceledException();
  Directory.CreateDirectory(Previous());SaveBundle(Path.Combine(Previous(),"GitHub-"+Guid.NewGuid()+".curuxa"),remote.data);return false;
 }
 async void SyncNow(bool manual){
  if(syncing||link==null||!Flush())return;
  syncing=true;int start=generation;lastCheck=DateTime.UtcNow;var cfg=link;
  Badge(Loc("Sincronizando…","Sincronizando…","Sinkronizatzen…","Sincronitzant…"));
  try{
   var remote=await Task.Run(()=>Inspect(cfg));
   if(IsDisposed||Disposing)return;
   if(generation!=start||g.IsCurrentCellInEditMode||!Enabled||dirty){Badge(PendingText());start=-1;return;}
   if(cfg.repo==null){cfg.login=remote.login;cfg.repo=remote.repo;StoreLink();}
   string local=Stamp();
   bool changed=local!=cfg.stamp;
   bool download=remote.data!=null;
   if(download&&changed){
    conflict=true;Badge(ReviewText());
    if(!manual)return;
    download=Resolve(remote);
   }
   if(download){
    applying=true;
    try{ApplyBundle(remote.data);}finally{applying=false;}
    local=Stamp();
   }else if(changed||remote.sha==""){
    var copy=Pack();
    remote.sha=await Task.Run(()=>Upload(cfg,remote,copy));
    if(IsDisposed||Disposing)return;
   }
   if(cfg.sha!=remote.sha||cfg.stamp!=local){cfg.sha=remote.sha;cfg.stamp=local;StoreLink();}
   queued=generation!=start;conflict=false;Badge(queued?PendingText():SyncedText());
  }catch(OperationCanceledException){Badge(ReviewText());}
  catch(Exception e){
   if(IsDisposed||Disposing)return;
   if(cfg.repo==null)link=null;
   Badge(T("Revisar"));
   if(manual){
    var web=e as WebException;var response=web==null?null:web.Response as HttpWebResponse;
    Notice((response==null?"":"HTTP "+(int)response.StatusCode+"\n")+Loc("Comproba a conexión, o token, o repositorio privado Cuaderno-Data e o contrasinal de sincronización.","Comprueba la conexión, el token, el repositorio privado Cuaderno-Data y la contraseña de sincronización.","Egiaztatu konexioa, tokena, Cuaderno-Data biltegi pribatua eta sinkronizazio-pasahitza.","Comprova la connexió, el testimoni, el repositori privat Cuaderno-Data i la contrasenya de sincronització."));
   }
  }finally{syncing=false;checkAt=DateTime.UtcNow.AddSeconds(start!=generation?3:60);}
 }
}
