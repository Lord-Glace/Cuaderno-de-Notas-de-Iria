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
#if PROTECTED
 const string Edition="Protegida";
#else
 const string Edition="Estandar";
#endif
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
 static byte[] FetchRelease(string ext){
 var r=(HttpWebRequest)WebRequest.Create(ReleaseRoot+Edition+ext);
 r.UserAgent="Iria-Windows";r.Timeout=12000;r.ReadWriteTimeout=15000;r.AllowAutoRedirect=false;
 using(var resp=(HttpWebResponse)r.GetResponse())using(var stream=resp.GetResponseStream())using(var buf=new MemoryStream()){
 if(resp.StatusCode!=HttpStatusCode.OK)throw new IOException();
 int n;byte[] block=new byte[16384];
 while((n=stream.Read(block,0,block.Length))>0){if(buf.Length+n>32000000)throw new IOException();buf.Write(block,0,n);}
 return buf.ToArray();
 }}
 async void CheckUpdates(){
 bool accepted=false;
 try{
 await Task.Delay(3200);if(IsDisposed||!Visible)return;
 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var manifest=await Task.Run(()=>Encoding.ASCII.GetString(FetchRelease(".release")));
 Version v;
 if(!VerifyRelease(manifest,null,out v)||v<=typeof(Notes).Assembly.GetName().Version||IsDisposed||!Visible||!Enabled)return;
 if(!Ask(Loc("Hai unha nova versión. Queres instalala?","Hay una versión nueva. ¿Quieres instalarla?","Bertsio berria dago. Instalatu nahi duzu?","Hi ha una versió nova. Vols instal·lar-la?")+"   "+v))return;
 accepted=true;
 byte[] bytes=await Task.Run(()=>FetchRelease(".exe"));
 if(IsDisposed||!Visible)return;
 if(!VerifyRelease(manifest,bytes,out v))throw new InvalidDataException();
 string file=Application.ExecutablePath;
 string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
 string previous=file+"."+Guid.NewGuid().ToString("N")+".old";
 try{
 using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
 if(!VerifyRelease(manifest,File.ReadAllBytes(temp),out v))throw new InvalidDataException();
 File.Move(file,previous);
 try{File.Move(temp,file);}catch{File.Move(previous,file);throw;}
 }finally{if(File.Exists(temp))File.Delete(temp);}
 Notice(Loc("Actualización instalada. Pecha e volve abrir o programa.","Actualización instalada. Cierra y vuelve a abrir el programa.","Eguneratzea instalatu da. Itxi eta ireki berriro programa.","Actualització instal·lada. Tanca i torna a obrir el programa."));
 }catch{if(accepted&&!IsDisposed)Notice(Loc("Non se puido instalar a actualización.","No se pudo instalar la actualización.","Ezin izan da eguneratzea instalatu.","No s’ha pogut instal·lar l’actualització."));}
 }
}

