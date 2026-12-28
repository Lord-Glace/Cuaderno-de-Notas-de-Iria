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
 public class LinkInfo {public string refresh;public long until;public string login,token,password,sha,stamp,repo;}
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

 static Dictionary<string,object> OAuth(string path,object body){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  return Request(path,null,ApiJson().Serialize(body));
 }
 const string ClientId="Iv23lifrRpBskYydlmEV";
 static void AssignAuth(LinkInfo cfg,Dictionary<string,object> data){
  string access=(string)data["access_token"],refresh=(string)data["refresh_token"];
  long until=DateTime.UtcNow.AddSeconds(Convert.ToInt32(data["expires_in"])-120).Ticks;
  cfg.token=access;cfg.refresh=refresh;cfg.until=until;
 }
 static void Renew(LinkInfo cfg){
  AssignAuth(cfg,OAuth("oauth/access_token",new{client_id=ClientId,grant_type="refresh_token",refresh_token=cfg.refresh}));
 }
 LinkInfo DeviceDialog(){
  using(var f=new Form{Text=Loc("Activar sincronización","Activar sincronización","Aktibatu sinkronizazioa","Activa la sincronització"),ClientSize=new Size(540,370),Font=Font,BackColor=BackColor,ForeColor=ink,Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent}){
   var help=new Label{Left=18,Top=15,Width=504,Height=115,Text=Loc("Só a primeira vez na túa conta. Crea Cuaderno-Data como privado se aínda non existe. Despois instala a aplicación só en Cuaderno-Data.","Solo la primera vez en tu cuenta. Crea Cuaderno-Data como privado si aún no existe. Después instala la aplicación solo en Cuaderno-Data.","Kontu bakoitzean behin bakarrik. Sortu Cuaderno-Data biltegi pribatu gisa, oraindik ez badago. Ondoren, instalatu aplikazioa Cuaderno-Data biltegian soilik.","Només el primer cop al teu compte. Crea Cuaderno-Data com a privat si encara no existeix. Després instal·la l’aplicació només a Cuaderno-Data.")};
   var create=new Button{Left=18,Top=132,Width=246,Height=46,Text="1 · "+Loc("Crear Cuaderno-Data","Crear Cuaderno-Data","Sortu Cuaderno-Data","Crea Cuaderno-Data")};
   var install=new Button{Left=272,Top=132,Width=250,Height=46,Text="2 · "+Loc("Instalar en GitHub","Instalar en GitHub","Instalatu GitHuben","Instal·la a GitHub")};
   var start=new Button{Left=18,Top=194,Width=504,Height=48,Text=Loc("Entrar con GitHub","Entrar con GitHub","Hasi saioa GitHubekin","Entra amb GitHub"),Tag=true};
   var manual=new Button{Left=18,Top=299,Width=180,Height=44,Text="Token",DialogResult=DialogResult.Retry};
   var cancel=new Button{Left=330,Top=299,Width=192,Height=44,Text=T("Cancelar"),DialogResult=DialogResult.Cancel};
   f.Controls.AddRange(new Control[]{help,create,install,start,manual,cancel});
   f.CancelButton=cancel;StyleButtons(f);TitleColor(f);
   Action<string> open=url=>{try{System.Diagnostics.Process.Start(url);}catch{help.Text=url;}};
   create.Click+=(o,e)=>open("https://github.com/new?name=Cuaderno-Data&visibility=private");
   install.Click+=(o,e)=>open("https://github.com/apps/cuaderno-de-notas-de-iria/installations/new");
   var auth=new LinkInfo();bool waiting=false,closed=false;
   f.FormClosed+=(o,e)=>closed=true;
   start.Click+=async (o,e)=>{
    if(waiting){open("https://github.com/login/device");return;}
    start.Enabled=false;
    try{
     var d=await Task.Run(()=>OAuth("device/code",new{client_id=ClientId}));
     if(closed)return;
     var end=DateTime.UtcNow.AddSeconds(Convert.ToInt32(d["expires_in"]));
     int seconds=Math.Max(5,Convert.ToInt32(d["interval"]));
     help.Text=Loc("Introduce este código en GitHub e volve aquí.","Introduce este código en GitHub y vuelve aquí.","Sartu kode hau GitHuben eta itzuli hona.","Introdueix aquest codi a GitHub i torna aquí.")+"\n\n"+(string)d["user_code"];
     waiting=true;start.Text=Loc("Abrir GitHub","Abrir GitHub","Ireki GitHub","Obre GitHub");start.Enabled=true;create.Visible=install.Visible=manual.Visible=false;
     while(DateTime.UtcNow<end){
      await Task.Delay(seconds*1000);if(closed)return;
      var r=await Task.Run(()=>OAuth("oauth/access_token",new{client_id=ClientId,device_code=(string)d["device_code"],grant_type="urn:ietf:params:oauth:grant-type:device_code"}));
      if(closed)return;
      if(r.ContainsKey("error")){
       if((string)r["error"]=="slow_down"){seconds+=5;continue;}
       if((string)r["error"]=="authorization_pending")continue;
       throw new IOException();
      }
      AssignAuth(auth,r);
      auth.login=await Task.Run(()=>{string login;FindRepo(auth,null,out login);return login;});
      if(!closed)f.DialogResult=DialogResult.OK;
      return;
     }
     throw new IOException();
    }catch{if(!closed){waiting=false;help.Text=Loc("Revisa a instalación en Cuaderno-Data e volve entrar.","Revisa la instalación en Cuaderno-Data y vuelve a entrar.","Egiaztatu instalazioa Cuaderno-Data biltegian eta hasi saioa berriro.","Revisa la instal·lació a Cuaderno-Data i torna a entrar.");start.Text=Loc("Entrar con GitHub","Entrar con GitHub","Hasi saioa GitHubekin","Entra amb GitHub");create.Visible=install.Visible=manual.Visible=start.Enabled=true;}}
   };
   var choice=f.ShowDialog(this);
   return choice==DialogResult.OK?auth:choice==DialogResult.Retry?new LinkInfo():null;
  }
 }
 void SyncPanel(){
  if(syncing||!Flush())return;
  using(var f=new Form{Text="GitHub · Cuaderno-Data",ClientSize=new Size(500,385),Font=Font,BackColor=BackColor,ForeColor=ink,Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent}){
   bool setup=link==null;
   var auth=setup?DeviceDialog():null;if(setup&&auth==null)return;
   bool device=setup&&auth.token!=null;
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
    if(device){
     info.Text=auth.login+"/Cuaderno-Data\n\n"+Loc("Usa o mesmo contrasinal de sincronización en todos os dispositivos.","Usa la misma contraseña de sincronización en todos tus dispositivos.","Erabili sinkronizazio-pasahitz bera gailu guztietan.","Fes servir la mateixa contrasenya de sincronització en tots els dispositius.");
     foreach(Control ctrl in f.Controls)if(ctrl.Top==101||ctrl==token)ctrl.Visible=false;
     f.ActiveControl=key;
    }else f.ActiveControl=token;
   }else{
    var unlink=new Button{Text=Loc("Desconectar","Desconectar","Deskonektatu","Desconnecta"),Tag="red",Left=18,Top=326,Width=143,Height=40,DialogResult=DialogResult.Abort};
    f.Controls.Add(unlink);
    f.Controls.Add(new Label{Left=18,Top=110,Width=464,Height=150,Text=syncButton.Text+"\n\n"+Loc("Se hai cambios nos dous dispositivos, escolle que copia conservar.","Si hay cambios en ambos dispositivos, elige qué copia conservar.","Bi gailuetan aldaketak badaude, aukeratu zer kopia gorde.","Si hi ha canvis als dos dispositius, tria quina còpia vols conservar.")});
   }
   ok.Click+=(o,e)=>{
    if(setup&&(!device&&token.Text.Trim().Length<8||key.Text.Length<12||key.Text!=again.Text)){info.Text=T("Revisar")+" · Token / "+Loc("Contrasinal","Contraseña","Pasahitza","Contrasenya")+" (12+)";return;}
    f.DialogResult=DialogResult.OK;
   };
   f.CancelButton=cancel;f.AcceptButton=ok;StyleButtons(f);TitleColor(f);
   var action=f.ShowDialog(this);
   if(action==DialogResult.Abort){
    try{File.Delete(LinkFile);link=null;conflict=queued=false;Badge(Loc("Conectar","Conectar","Konektatu","Connecta"));}catch{Notice(T("Revisar"));}
    return;
   }
   if(action!=DialogResult.OK)return;
   if(setup){link=auth;if(!device)link.token=token.Text.Trim();link.password=key.Text;link.sha="";}
   token.Clear();key.Clear();again.Clear();SyncNow(true);
  }
 }
 static JavaScriptSerializer ApiJson(){return new JavaScriptSerializer{MaxJsonLength=67108864};}
 static byte[] Api(string route,string token,string body=null,bool raw=false){
  var req=(HttpWebRequest)WebRequest.Create((token==null?"https://github.com/login/":"https://api.github.com/")+route);
  req.UserAgent="Iria-Windows/1.49";req.Timeout=20000;req.ReadWriteTimeout=20000;req.AllowAutoRedirect=false;
  if(token!=null)req.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
  req.Accept=raw?"application/vnd.github.raw+json":"application/vnd.github+json";
  if(body!=null){req.Method=token==null||route=="user/repos"?"POST":"PUT";var b=Encoding.UTF8.GetBytes(body);req.ContentType="application/json";req.ContentLength=b.Length;using(var stream=req.GetRequestStream())stream.Write(b,0,b.Length);}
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
 sealed class MissingRepo:Exception{
  public string login,owner;
  public MissingRepo(string name,string id){login=name;owner=id;}
 }
 static Dictionary<string,object> FindRepo(LinkInfo cfg,MissingRepo create,out string login){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var user=Request("user",cfg.token);login=(string)user["login"];
  if(!System.Text.RegularExpressions.Regex.IsMatch(login,"^[a-zA-Z0-9-]+$"))throw new InvalidDataException();
  string owner=user["id"].ToString();
  if(create!=null&&(create.owner!=owner||create.login!=login))throw new InvalidDataException();
  Dictionary<string,object> repo;
  try{repo=Request("repos/"+login+"/Cuaderno-Data",cfg.token);}
  catch(WebException ex){
   var response=ex.Response as HttpWebResponse;
   if(response==null||response.StatusCode!=HttpStatusCode.NotFound||cfg.repo!=null)throw;
   response.Dispose();
   if(create==null)throw new MissingRepo(login,owner);
   repo=Request("user/repos",cfg.token,ApiJson().Serialize(new{name="Cuaderno-Data",@private=true,auto_init=true}));
  }
  string id=repo["id"].ToString();
  if(!(bool)repo["private"]||(bool)repo["fork"]||!String.Equals((string)repo["full_name"],login+"/Cuaderno-Data",StringComparison.OrdinalIgnoreCase)||
   ((Dictionary<string,object>)repo["owner"])["id"].ToString()!=user["id"].ToString()||cfg.repo!=null&&id!=cfg.repo)throw new InvalidDataException();
  return repo;
 }
 async Task OfferRepo(MissingRepo missing){
  using(var f=new Form{Text=missing.login+"/Cuaderno-Data",ClientSize=new Size(525,330),Font=Font,BackColor=BackColor,ForeColor=ink,Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent}){
   var info=new Label{Left=18,Top=15,Width=489,Height=138,Text=Loc(
    "GitHub non amosa este repositorio. Se xa existe, revisa os permisos. Queres crealo como privado? Usa un token temporal da mesma conta con Repository creation (write). Non se gardará.",
    "GitHub no muestra este repositorio. Si ya existe, revisa los permisos. ¿Quieres crearlo como privado? Usa un token temporal de la misma cuenta con Repository creation (write). No se guardará.",
    "GitHubek ez du biltegi hau erakusten. Lehendik badago, egiaztatu baimenak. Biltegi pribatu gisa sortu nahi duzu? Erabili kontu bereko behin-behineko tokena, Repository creation (write) baimenarekin. Ez da gordeko.",
    "GitHub no mostra aquest repositori. Si ja existeix, revisa els permisos. Vols crear-lo com a privat? Fes servir un testimoni temporal del mateix compte amb Repository creation (write). No es desarà.")};
   var token=new TextBox{Left=18,Top=207,Width=489,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink};
   var generate=new Button{Left=18,Top=155,Height=38,Width=240,Text=Loc("Xerar token","Generar token","Sortu tokena","Genera un testimoni")};
   generate.Click+=(o,e)=>{try{System.Diagnostics.Process.Start("https://github.com/settings/personal-access-tokens/new?name=Iria-Inicio&expires_in=1");}catch{Notice("github.com/settings/personal-access-tokens");}};
   var cancel=new Button{Left=18,Top=267,Width=165,Height=40,Text=T("Cancelar"),DialogResult=DialogResult.Cancel};
   var ok=new Button{Left=198,Top=267,Width=309,Height=40,Tag=true,Enabled=false,Text=Loc("Crear repositorio privado","Crear repositorio privado","Sortu biltegi pribatua","Crea un repositori privat"),DialogResult=DialogResult.OK};
   token.TextChanged+=(o,e)=>ok.Enabled=token.Text.Trim().Length>=8;
   f.Controls.AddRange(new Control[]{info,generate,token,cancel,ok});f.CancelButton=cancel;StyleButtons(f);TitleColor(f);
   if(f.ShowDialog(this)!=DialogResult.OK)return;
   var temp=new LinkInfo{token=token.Text.Trim()};token.Clear();
   try{
    await Task.Run(()=>{string login;FindRepo(temp,missing,out login);});
    if(IsDisposed||Disposing)return;
    Notice(missing.login+"/Cuaderno-Data\n"+Loc("Revoga o token temporal e conecta cun token só para este repositorio.","Revoca el token temporal y conecta con un token solo para este repositorio.","Ezeztatu behin-behineko tokena eta konektatu biltegi honetarako bakarrik den token batekin.","Revoca el testimoni temporal i connecta amb un testimoni només per a aquest repositori."));
    BeginInvoke(new Action(SyncPanel));
   }catch(Exception){
    if(!IsDisposed&&!Disposing)Notice(Loc("Comproba a conta, o permiso de creación e se xa existe Cuaderno-Data.","Comprueba la cuenta, el permiso de creación y si ya existe Cuaderno-Data.","Egiaztatu kontua, sortzeko baimena eta Cuaderno-Data lehendik dagoen.","Comprova el compte, el permís de creació i si Cuaderno-Data ja existeix."));
   }finally{temp.token=null;}
  }
 }
 static Remote Inspect(LinkInfo cfg){
  string login;
  var repo=FindRepo(cfg,null,out login);
  string id=repo["id"].ToString();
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
   if(cfg.refresh!=null&&DateTime.UtcNow.Ticks>=cfg.until){await Task.Run(()=>Renew(cfg));if(IsDisposed)return;StoreLink();}
   Remote remote=null;MissingRepo absent=null;
   try{remote=await Task.Run(()=>Inspect(cfg));}catch(MissingRepo missing){absent=missing;}
   if(absent!=null){
    link=null;Badge(Loc("Conectar","Conectar","Konektatu","Connecta"));
    if(manual&&!IsDisposed&&!Disposing){if(cfg.refresh==null)await OfferRepo(absent);else Notice(Loc("Revisa a instalación en Cuaderno-Data e volve entrar.","Revisa la instalación en Cuaderno-Data y vuelve a entrar.","Egiaztatu instalazioa Cuaderno-Data biltegian eta hasi saioa berriro.","Revisa la instal·lació a Cuaderno-Data i torna a entrar."));}
    return;
   }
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
