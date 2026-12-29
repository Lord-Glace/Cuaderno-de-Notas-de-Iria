using System;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Threading.Tasks;
partial class Notes {
 const string ReleaseRoot="https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/windows/";
 const string VerifyKey="<RSAKeyValue><Modulus>vqL93OTGwDnPqO5yKLdZrdgnfb8LtaQ4Bi5PnzRnGRat9HBvj55mwr42E0SP/hTpPWez8z3tjma8s1INAzVdq2IaL31SfQnFTxz4m7D1mkLaopE+Ly0mAFwysVoE9Pc1wuGtAGLqzKLQVFSZJmLaItCd5WtZLlzVBKwTcP5kRqO0fXW1IAwYPJP2Gc23tBokhxKpEraPSeFiaN2AHdB+D9TQHkntQNFPrOz8vngxbnmzAhzCOMPowqf+YA91gph5bUxkM+i5yX5MvtZAN8LKRgx2SyCsFbah6TGM6aTOGylPWJkxZyZQd9PWWNsT/IgcxC3RLqt1nzvqNmCYUPJo/prB7HaSqZAUxtV8zOVt9erh9BfoqlRYU9f9l1NA952V3lqS310EKkvU/svjcbeyndrDxVpWq3adBv4Zakq6rtDYuEZYXloKMxrlij4T9NI9cO6p7k6hWJaCxGj4Robe6RH3HrXd6bDV3xFNFkd84e3S5E5GgcSk+rBg2ZjoJwmN</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 const string Edition="Protegida";
 static bool VerifyRelease(string manifest,byte[] file,out Version version){
 version=null;
 try{
 var parts=manifest.Trim().Split('|');
 if(parts.Length!=4||parts[0]!=Edition||!Version.TryParse(parts[1],out version)||version.ToString()!=parts[1])return false;
 using(var rsa=new RSACryptoServiceProvider()){
 rsa.PersistKeyInCsp=false;rsa.FromXmlString(VerifyKey);
 if(!rsa.VerifyData(Encoding.ASCII.GetBytes(string.Join("|",parts,0,3)),"SHA256",Convert.FromBase64String(parts[3])))return false;
 }
 if(file!=null)using(var hash=SHA256.Create()){
 if(Convert.ToBase64String(hash.ComputeHash(file))!=parts[2])return false;
 }
 return true;
 }catch{return false;}
 }
 static byte[] FetchRelease(string ext,string suffix=""){
 var r=(HttpWebRequest)WebRequest.Create(ReleaseRoot+(ext==".exe"?"Cuaderno%20de%20notas%20de%20Iria":Edition)+ext+suffix);
 r.UserAgent="Iria-Windows";r.Timeout=12000;r.ReadWriteTimeout=15000;r.AllowAutoRedirect=false;
 using(var resp=(HttpWebResponse)r.GetResponse())using(var stream=resp.GetResponseStream())using(var buf=new MemoryStream()){
 if(resp.StatusCode!=HttpStatusCode.OK)throw new IOException();
 int n;byte[] block=new byte[16384];
 while((n=stream.Read(block,0,block.Length))>0){if(buf.Length+n>32000000)throw new IOException();buf.Write(block,0,n);}
 return buf.ToArray();
 }}
 static byte[] DownloadVerified(string manifest){
  Version version;
  if(!VerifyRelease(manifest,null,out version))throw new InvalidDataException();
  string revision=Uri.EscapeDataString(manifest.Split('|')[2]);
  for(int n=0;n<3;n++){
   try{
    byte[] data=FetchRelease(".exe","?sha256="+revision+"&attempt="+n);
    if(VerifyRelease(manifest,data,out version))return data;
    if(n==2)throw new InvalidDataException();
   }catch(WebException){if(n==2)throw;}
   System.Threading.Thread.Sleep(700*(n+1));
  }
  throw new InvalidDataException();
 }
 static void InstallVerified(string file,byte[] bytes,string manifest){
  Version v;
  if(!VerifyRelease(manifest,bytes,out v))throw new InvalidDataException();
  string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  string previous=file+"."+Guid.NewGuid().ToString("N")+".old";
  try{
   using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
   if(!VerifyRelease(manifest,File.ReadAllBytes(temp),out v))throw new InvalidDataException();
   ReplaceBuild(file,temp,previous);
  }finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 static void ReplaceBuild(string file,string temp,string previous){
  var original=File.GetAttributes(file);
  bool moved=false;
  try{
   for(int n=0;;n++){
    try{
     File.SetAttributes(file,original|FileAttributes.Hidden);
     File.Move(file,previous);
     moved=true;
     break;
    }catch(IOException ex){
     int code=ex.HResult&65535;
     if(n>=5||(code!=32&&code!=33))throw;
     System.Threading.Thread.Sleep(400);
    }
   }
   File.Move(temp,file);
  }catch{
   if(moved){
    try{File.Move(previous,file);}
    catch{File.SetAttributes(previous,original);throw;}
   }
   File.SetAttributes(file,original);
   throw;
  }
 }
 static void RemovePreviousBuilds(string executable){
  try{
   var current=typeof(Notes).Assembly.GetName().Version;
   if(!File.Exists(executable)||Path.GetExtension(executable).ToLowerInvariant()!=".exe")return;
   var info=System.Diagnostics.FileVersionInfo.GetVersionInfo(executable);
   if(info.FileVersion!=current.ToString()||info.ProductName!="Cuaderno de Notas de Iria")return;
   string prefix=Path.GetFileName(executable)+".";
   foreach(string path in Directory.EnumerateFiles(Path.GetDirectoryName(executable),"*.old")){
    string name=Path.GetFileName(path);
    Guid id;
    if(name.Length!=prefix.Length+36||!name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||
       !name.EndsWith(".old",StringComparison.OrdinalIgnoreCase)||
       !Guid.TryParseExact(name.Substring(prefix.Length,32),"N",out id))continue;
    try{
     if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)continue;
     var old=System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
     Version version;
     if(old.ProductName!=info.ProductName||!Version.TryParse(old.FileVersion,out version)||version>=current)continue;
     File.Delete(path);
    }catch(Exception){ /* A locked backup can be retried on the next launch. */ }
   }
  }catch(Exception){ /* Cleanup must never prevent startup or update checks. */ }
 }
 readonly object updateLock=new object();
 string installedPath=Application.ExecutablePath;
 static string RenameDesktopFile(string file,string desktop,string title){
  if(String.IsNullOrEmpty(desktop)||!String.Equals(Path.GetDirectoryName(file),desktop,StringComparison.OrdinalIgnoreCase))return file;
  var names=new[]{"Cuaderno de Notas de Iria","Caderno de Notas de Iria","Iriaren nota-koadernoa","Quadern de notes de l’Iria"};
  if(!Array.Exists(names,n=>String.Equals(n+".exe",Path.GetFileName(file),StringComparison.OrdinalIgnoreCase))||!Array.Exists(names,n=>n==title))return file;
  string target=Path.Combine(desktop,title+".exe");
  if(String.Equals(file,target,StringComparison.OrdinalIgnoreCase))return file;
  if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return file;
  if(System.Diagnostics.FileVersionInfo.GetVersionInfo(file).ProductName!="Cuaderno de Notas de Iria")return file;
  File.Move(file,target);
  return target;
 }
 void LocalizeDesktopFile(){
  try{
   lock(updateLock){
    installedPath=RenameDesktopFile(installedPath,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),T("Cuaderno de Notas de Iria"));
   }
  }catch(Exception){
   Notice(Loc("Non se puido cambiar o nome do ficheiro no escritorio. Comproba se xa existe outro co mesmo nome.","No se pudo renombrar el archivo del escritorio. Comprueba si ya existe otro con ese nombre.","Ezin izan da mahaigaineko fitxategiaren izena aldatu. Egiaztatu izen bereko beste bat dagoen.","No s’ha pogut canviar el nom del fitxer de l’escriptori. Comprova si ja n’hi ha un amb aquest nom."));
  }
 }
 readonly Button updateButton=new Button{Width=38,Dock=DockStyle.Right};
 bool checkingUpdate,manualRequested,restartPending;
 void UpdateCaption(){
  string caption=checkingUpdate?Loc("Comprobando…","Comprobando…","Egiaztatzen…","Comprovant…"):
   Loc("Buscar actualizacións","Buscar actualizaciones","Bilatu eguneratzeak","Cerca actualitzacions");
  updateButton.Text=checkingUpdate?"…":"↻";
  updateButton.AccessibleName=caption;
  dayTip.SetToolTip(updateButton,caption);
 }
 static string VisibleVersion(Version v){return v.Build==0&&v.Revision==0?v.ToString(2):v.ToString();}
 async void CheckUpdates(bool manual=false){
 if(!manual){
  lock(updateLock){RemovePreviousBuilds(installedPath);}
  await Task.Delay(3200);
  if(IsDisposed||!Visible||manualRequested)return;
 }else manualRequested=true;
 if(checkingUpdate)return;
 if(restartPending){
  Notice(Loc("Pecha e abre o programa para completar a actualización.","Cierra y abre el programa para completar la actualización.","Itxi eta ireki programa eguneratzea osatzeko.","Tanca i obre el programa per completar l’actualització."));return;
 }
 checkingUpdate=true;updateButton.Enabled=false;UpdateCaption();
 string current=VisibleVersion(typeof(Notes).Assembly.GetName().Version);
 string label=Loc("Versión instalada","Versión instalada","Instalatutako bertsioa","Versió instal·lada")+" "+current;

 bool accepted=false,installing=false;
 try{

 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var manifest=await Task.Run(()=>Encoding.ASCII.GetString(FetchRelease(".release",manual?"?check="+DateTime.UtcNow.Ticks:"")));
 Version v;
 if(IsDisposed||!Visible||!Enabled)return;
 if(!VerifyRelease(manifest,null,out v))throw new InvalidDataException();
 if(v<=typeof(Notes).Assembly.GetName().Version){
  if(manual)Notice(label+"\n"+Loc("O programa está ao día.","El programa está al día.","Programa eguneratuta dago.","El programa està al dia."));
  return;
 }
 if(!Ask(label+"\n"+Loc("Hai unha nova versión. Queres instalala?","Hay una versión nueva. ¿Quieres instalarla?","Bertsio berria dago. Instalatu nahi duzu?","Hi ha una versió nova. Vols instal·lar-la?")+"   "+VisibleVersion(v)))return;
 accepted=true;
 byte[] bytes=await Task.Run(()=>DownloadVerified(manifest));
 if(IsDisposed||!Visible)return;
 installing=true;
 await Task.Run(()=>{lock(updateLock){InstallVerified(installedPath,bytes,manifest);}});
 if(IsDisposed)return;
 restartPending=true;
 Notice(Loc("Actualización instalada. Pecha e volve abrir o programa.","Actualización instalada. Cierra y vuelve a abrir el programa.","Eguneratzea instalatu da. Itxi eta ireki berriro programa.","Actualització instal·lada. Tanca i torna a obrir el programa."));
 }catch(Exception ex){
  if(IsDisposed)return;
 if(!accepted){
  if(manual)Notice(label+"\n"+Loc("Non se puido comprobar se hai actualizacións. Téntao máis tarde.","No se pudo comprobar si hay actualizaciones. Inténtalo más tarde.","Ezin izan da egiaztatu eguneratzerik dagoen. Saiatu geroago.","No s’ha pogut comprovar si hi ha actualitzacions. Torna-ho a provar més tard."));
  return;
 }
  string message;
  if(ex is InvalidDataException)message=Loc("A descarga non coincide coa firma. Téntao máis tarde.","La descarga no coincide con la firma. Inténtalo más tarde.","Deskarga ez dator bat sinadurarekin. Saiatu geroago.","La descàrrega no coincideix amb la signatura. Torna-ho a provar més tard.");
  else if(!installing)message=Loc("Fallou a descarga. Comproba a conexión.","Falló la descarga. Comprueba la conexión.","Deskargak huts egin du. Egiaztatu konexioa.","Ha fallat la descàrrega. Comprova la connexió.");
  else if(ex is UnauthorizedAccessException)message=Loc("Sen permiso para actualizar nesta carpeta.","Sin permiso para actualizar en esta carpeta.","Ez dago karpeta honetan eguneratzeko baimenik.","Sense permís per actualitzar en aquesta carpeta.");
  else message=Loc("Non se puido substituír o programa. Pecha as outras copias e téntao de novo.","No se pudo sustituir el programa. Cierra las otras copias y vuelve a intentarlo.","Ezin izan da programa ordeztu. Itxi beste kopiak eta saiatu berriro.","No s’ha pogut substituir el programa. Tanca les altres còpies i torna-ho a provar.");
  Notice(message+" (0x"+ex.HResult.ToString("X8")+")");
 }finally{
  checkingUpdate=false;
  if(!IsDisposed){updateButton.Enabled=true;UpdateCaption();}
 }
 }
}
