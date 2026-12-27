using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

// MOUCHO01 + 16 byte salt + 12 byte nonce + 16 byte tag + ciphertext.
// PBKDF2-HMAC-SHA256, 600000 rounds. AES-256-GCM via Windows CNG.
sealed class Moucho : IDisposable {
 const string dll="bcrypt.dll";
 [DllImport(dll,CharSet=CharSet.Unicode)] static extern int BCryptOpenAlgorithmProvider(out IntPtr h,string name,string impl,int flags);
 [DllImport(dll)] static extern int BCryptCloseAlgorithmProvider(IntPtr h,int flags);
 [DllImport(dll)] static extern int BCryptDeriveKeyPBKDF2(IntPtr h,byte[] pass,int len,byte[] salt,int n,ulong count,[Out] byte[] key,int size,int flags);
 [DllImport(dll,CharSet=CharSet.Unicode)] static extern int BCryptSetProperty(IntPtr h,string prop,byte[] val,int len,int flags);
 [DllImport(dll)] static extern int BCryptGenerateSymmetricKey(IntPtr h,out IntPtr k,IntPtr obj,int size,byte[] key,int len,int flags);
 [DllImport(dll)] static extern int BCryptDestroyKey(IntPtr key);
 [DllImport(dll)] static extern int BCryptEncrypt(IntPtr k,byte[] input,int n,ref Info auth,IntPtr iv,int ivSize,[Out] byte[] output,int size,out int written,int flags);
 [DllImport(dll)] static extern int BCryptDecrypt(IntPtr k,byte[] input,int n,ref Info auth,IntPtr iv,int ivSize,[Out] byte[] output,int size,out int written,int flags);
 [StructLayout(LayoutKind.Sequential)] struct Info{
 public int size,version;public IntPtr nonce;public int nonceLen;public IntPtr aad;public int aadLen;public IntPtr tag;public int tagLen;public IntPtr ctx;public int ctxLen,extra;public ulong total;public int flags;
 }
 static readonly byte[] magic=Encoding.ASCII.GetBytes("MOUCHO01");
 readonly byte[] salt;
 IntPtr key;
 static void Check(int result){if(result!=0)throw new CryptographicException(result);}
 static byte[] RandomBytes(int n){var b=new byte[n];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);return b;}
 static byte[] Salt(byte[] envelope){
 if(envelope.Length<=52||!magic.SequenceEqual(envelope.Take(8)))throw new InvalidDataException();
 return envelope.Skip(8).Take(16).ToArray();
 }
 public bool Matches(byte[] envelope){return salt.SequenceEqual(Salt(envelope));}
 public Moucho(string password,byte[] envelope){
 salt=envelope==null?RandomBytes(16):Salt(envelope);
 byte[] pw=Encoding.UTF8.GetBytes(password.Normalize()),raw=new byte[32];
 IntPtr sha=IntPtr.Zero,aes=IntPtr.Zero;
 try{
 Check(BCryptOpenAlgorithmProvider(out sha,"SHA256",null,8));
 Check(BCryptDeriveKeyPBKDF2(sha,pw,pw.Length,salt,16,600000,raw,32,0));
 Check(BCryptOpenAlgorithmProvider(out aes,"AES",null,0));
 var mode=Encoding.Unicode.GetBytes("ChainingModeGCM\0");
 Check(BCryptSetProperty(aes,"ChainingMode",mode,mode.Length,0));
 Check(BCryptGenerateSymmetricKey(aes,out key,IntPtr.Zero,0,raw,32,0));
 }finally{
 Array.Clear(raw,0,raw.Length);Array.Clear(pw,0,pw.Length);
 if(sha!=IntPtr.Zero)BCryptCloseAlgorithmProvider(sha,0);
 if(aes!=IntPtr.Zero)BCryptCloseAlgorithmProvider(aes,0);
 }}
 public void Dispose(){if(key!=IntPtr.Zero){BCryptDestroyKey(key);key=IntPtr.Zero;}}
 byte[] Transform(byte[] data,byte[] header,bool enc){
 var handle=GCHandle.Alloc(header,GCHandleType.Pinned);
 try{
 var start=handle.AddrOfPinnedObject();
 var auth=new Info{size=Marshal.SizeOf(typeof(Info)),version=1,nonce=IntPtr.Add(start,24),nonceLen=12,aad=start,aadLen=24,tag=IntPtr.Add(start,36),tagLen=16};
 int len=data.Length,n;
 var result=new byte[len];
 int ret=enc?BCryptEncrypt(key,data,len,ref auth,IntPtr.Zero,0,result,len,out n,0):BCryptDecrypt(key,data,len,ref auth,IntPtr.Zero,0,result,len,out n,0);
 if(ret!=0||n!=len){Array.Clear(result,0,result.Length);throw new CryptographicException();}
 return result;
 }finally{handle.Free();}}
 public byte[] Seal(byte[] data){
 if(data.Length==0)throw new InvalidDataException();
 var header=new byte[52];magic.CopyTo(header,0);salt.CopyTo(header,8);RandomBytes(12).CopyTo(header,24);
 var encrypted=Transform(data,header,true);
 return header.Concat(encrypted).ToArray();
 }
 public byte[] Open(byte[] envelope){
 if(!Matches(envelope))throw new CryptographicException();
 return Transform(envelope.Skip(52).ToArray(),envelope.Take(52).ToArray(),false);
 }
 public void Save(string file,byte[] clear,bool replace){
 string tmp=file+"."+Guid.NewGuid()+".tmp";
 byte[] encrypted=Seal(clear);
 try{
 using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(encrypted,0,encrypted.Length);f.Flush(true);}
 var check=Open(File.ReadAllBytes(tmp));
 try{if(!check.SequenceEqual(clear))throw new IOException();}finally{Array.Clear(check,0,check.Length);}
 if(replace&&File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
