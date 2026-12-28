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
 [DllImport("credui.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern bool CredUnPackAuthenticationBufferW(uint flags,IntPtr buffer,int size,StringBuilder user,ref int userSize,StringBuilder domain,ref int domainSize,IntPtr password,ref int passwordSize);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern bool LogonUserW(string user,string domain,IntPtr password,int type,int provider,out IntPtr token);
 [DllImport("kernel32.dll")]
 static extern bool CloseHandle(IntPtr handle);
 static void Erase(IntPtr ptr,int count){
  if(ptr!=IntPtr.Zero)for(int i=0;i<count;i++)Marshal.WriteByte(ptr,i,0);
 }
 internal static bool Verify(IntPtr owner,string message){
  using(var current=WindowsIdentity.GetCurrent()){
   var expected=current.User;
   if(expected==null||current.IsAnonymous||current.IsGuest||current.IsSystem)return false;
   var info=new PromptInfo{size=Marshal.SizeOf(typeof(PromptInfo)),owner=owner,caption="Cuaderno de Notas de Iria",message=message+"\n"+current.Name};
   IntPtr buffer=IntPtr.Zero,password=IntPtr.Zero,token=IntPtr.Zero;
   int size=0;uint package=0;
   const int capacity=1024;
   const uint currentUser=0x200,securePrompt=0x1000,protectedCredentials=1;
   try{
    if(CredUIPromptForWindowsCredentialsW(ref info,0,ref package,IntPtr.Zero,0,out buffer,out size,IntPtr.Zero,currentUser|securePrompt)!=0)return false;
    if(buffer==IntPtr.Zero||size<=0)return false;
    int u=capacity,d=capacity,p=capacity;
    var user=new StringBuilder(u);var domain=new StringBuilder(d);
    password=Marshal.AllocHGlobal(capacity*2);
    Erase(password,capacity*2);
    if(!CredUnPackAuthenticationBufferW(protectedCredentials,buffer,size,user,ref u,domain,ref d,password,ref p)||Marshal.ReadInt16(password)==0)return false;
    string name=user.ToString(),realm=domain.ToString();
    int sep=name.IndexOf('\\');
    if(sep>=0){realm=name.Substring(0,sep);name=name.Substring(sep+1);}
    if(String.IsNullOrEmpty(name))return false;
    if(realm.Length==0)realm=name.Contains("@")?null:Environment.UserDomainName;
    if(!LogonUserW(name,realm,password,2,0,out token))return false;
    using(var verified=new WindowsIdentity(token))return expected.Equals(verified.User);
   }finally{
    if(token!=IntPtr.Zero)CloseHandle(token);
    if(password!=IntPtr.Zero){Erase(password,capacity*2);Marshal.FreeHGlobal(password);}
    if(buffer!=IntPtr.Zero){Erase(buffer,size);Marshal.FreeCoTaskMem(buffer);}
   }
  }
 }
}
