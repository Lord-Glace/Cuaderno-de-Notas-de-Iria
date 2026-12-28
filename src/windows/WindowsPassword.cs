using System;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

internal static class WindowsPassword {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct PromptInfo {
  public int size;
  public IntPtr owner;
  public string message,caption;
  public IntPtr banner;
 }
 [DllImport("credui.dll",ExactSpelling=true)]
 static extern int CredUIPromptForWindowsCredentialsW(ref PromptInfo info,int error,ref uint package,IntPtr input,int inputSize,out IntPtr output,out int outputSize,IntPtr save,uint flags);
 [DllImport("credui.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern bool CredUnPackAuthenticationBufferW(uint flags,IntPtr buffer,int size,StringBuilder user,ref int userSize,StringBuilder domain,ref int domainSize,IntPtr password,ref int passwordSize);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern bool LogonUserW(string user,string domain,IntPtr password,int type,int provider,out IntPtr token);
 [DllImport("kernel32.dll")]
 static extern bool CloseHandle(IntPtr handle);
 static void Erase(IntPtr ptr,int count){
  if(ptr!=IntPtr.Zero)for(int i=0;i<count;i++)Marshal.WriteByte(ptr,i,0);
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct InternetIdentity {
  public int enabled,flags;
  public string provider,principal;
  public IntPtr sid;
 }
 [DllImport("netapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int NetUserGetInfo(string server,string account,int level,out IntPtr data);
 [DllImport("netapi32.dll")]
 static extern int NetApiBufferFree(IntPtr data);
 internal static string LinkedAccount(SecurityIdentifier expected){
  IntPtr ptr;
  if(NetUserGetInfo(null,Environment.UserName,24,out ptr)!=0||ptr==IntPtr.Zero)return null;
  try{
   var data=(InternetIdentity)Marshal.PtrToStructure(ptr,typeof(InternetIdentity));
   if(data.enabled!=0&&data.sid!=IntPtr.Zero&&expected.Equals(new SecurityIdentifier(data.sid))&&
      String.Equals(data.provider,"MicrosoftAccount",StringComparison.OrdinalIgnoreCase)&&!String.IsNullOrWhiteSpace(data.principal))return data.principal;
   return null;
  }finally{NetApiBufferFree(ptr);}
 }
 // The Microsoft credential provider returns a protected, package-specific
 // response. Let Windows authenticate it without unpacking the password.
 [StructLayout(LayoutKind.Sequential)]
 struct Origin { public ushort length,capacity; public IntPtr text; }
 [StructLayout(LayoutKind.Sequential)]
 struct Source { public long name; public uint low; public int high; }
 [StructLayout(LayoutKind.Sequential)]
 struct Quota { public UIntPtr paged,nonpaged,min,max,file; public long time; }
 [DllImport("secur32.dll")] static extern int LsaConnectUntrusted(out IntPtr handle);
 [DllImport("secur32.dll")] static extern int LsaDeregisterLogonProcess(IntPtr handle);
 [DllImport("secur32.dll")] static extern int LsaFreeReturnBuffer(IntPtr buffer);
 [DllImport("advapi32.dll")] static extern uint LsaNtStatusToWinError(int status);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool AllocateLocallyUniqueId(out long id);
 [DllImport("secur32.dll")]
 static extern int LsaLogonUser(IntPtr handle,ref Origin origin,int type,uint package,IntPtr response,int length,
  IntPtr groups,ref Source source,out IntPtr profile,out uint profileSize,out long logonId,
  out IntPtr token,out Quota quotas,out int detail);
 static bool MicrosoftIdentity(SecurityIdentifier expected,uint package,IntPtr response,int length,out string reason){
  reason="SID";
  IntPtr handle,profile=IntPtr.Zero,token=IntPtr.Zero;
  long luid;
  if(!AllocateLocallyUniqueId(out luid)){reason="Windows "+Marshal.GetLastWin32Error();return false;}
  int status=LsaConnectUntrusted(out handle);
  if(status!=0){reason="LSA "+LsaNtStatusToWinError(status);return false;}
  var origin=new Origin();
  try{
   origin.text=Marshal.StringToHGlobalAnsi("Cuaderno");origin.length=8;origin.capacity=9;
   var source=new Source{name=BitConverter.ToInt64(Encoding.ASCII.GetBytes("Cuaderno"),0),low=(uint)luid,high=(int)(luid>>32)};
   uint profileSize;long login;Quota quotas;int detail;
   const int interactive=2;
   status=LsaLogonUser(handle,ref origin,interactive,package,response,length,IntPtr.Zero,ref source,
    out profile,out profileSize,out login,out token,out quotas,out detail);
   if(status!=0){
    uint error=LsaNtStatusToWinError(status);
    if(detail!=0&&LsaNtStatusToWinError(detail)==1909)error=1909;
    reason="Windows "+error;return false;
   }
   if(token==IntPtr.Zero)return false;
   using(var account=new WindowsIdentity(token))return expected.Equals(account.User);
  }finally{
   if(token!=IntPtr.Zero)CloseHandle(token);
   if(profile!=IntPtr.Zero)LsaFreeReturnBuffer(profile);
   if(origin.text!=IntPtr.Zero)Marshal.FreeHGlobal(origin.text);
   LsaDeregisterLogonProcess(handle);
  }
 }
 internal static bool Verify(IntPtr owner,string message,out string reason){
  reason="SID";
  using(var current=WindowsIdentity.GetCurrent()){
   var expected=current.User;
   if(expected==null||current.IsAnonymous||current.IsGuest||current.IsSystem)return false;
   string linked=LinkedAccount(expected);
   var info=new PromptInfo{size=Marshal.SizeOf(typeof(PromptInfo)),owner=owner,caption="Cuaderno de Notas de Iria",message=message+"\n"+(linked??current.Name)};
   IntPtr buffer=IntPtr.Zero,password=IntPtr.Zero,token=IntPtr.Zero;
   int size=0;uint package=0;
   const int capacity=1024;
   const uint currentUser=0x200,securePrompt=0x1000,protectedCredentials=1;
   try{
    int rc=CredUIPromptForWindowsCredentialsW(ref info,0,ref package,IntPtr.Zero,0,out buffer,out size,IntPtr.Zero,currentUser|securePrompt);
    if(rc!=0){reason=rc==1223?"cancel":"UI "+rc;return false;}
    if(buffer==IntPtr.Zero||size<=0){reason="UI";return false;}
    if(linked!=null)return MicrosoftIdentity(expected,package,buffer,size,out reason);
    int u=capacity,d=capacity,p=capacity;
    var user=new StringBuilder(u);var domain=new StringBuilder(d);
    password=Marshal.AllocHGlobal(capacity*2);
    Erase(password,capacity*2);
    if(!CredUnPackAuthenticationBufferW(protectedCredentials,buffer,size,user,ref u,domain,ref d,password,ref p)){reason="CredUI "+Marshal.GetLastWin32Error();return false;}
    if(Marshal.ReadInt16(password)==0){reason="empty";return false;}
    string name=user.ToString(),realm=domain.ToString();
    int sep=name.IndexOf('\\');
    if(sep>=0){realm=name.Substring(0,sep);name=name.Substring(sep+1);}
    if(String.IsNullOrWhiteSpace(name))return false;
    if(realm.Length==0)realm=name.Contains("@")?null:Environment.UserDomainName;
    if(!LogonUserW(name,realm,password,2,0,out token)){reason="Windows "+Marshal.GetLastWin32Error();return false;}
    using(var verified=new WindowsIdentity(token))return expected.Equals(verified.User);
   }finally{
    if(token!=IntPtr.Zero)CloseHandle(token);
    if(password!=IntPtr.Zero){Erase(password,capacity*2);Marshal.FreeHGlobal(password);}
    if(buffer!=IntPtr.Zero){Erase(buffer,size);Marshal.FreeCoTaskMem(buffer);}
   }
  }
 }
}
