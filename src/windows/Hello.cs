using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Security.Credentials.UI;
internal static class Hello {
 [ComImport,Guid("39e050c3-4e74-441a-8dc0-b81104df949c"),InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
 interface IVerifier {
  [return:MarshalAs(UnmanagedType.IInspectable)]
  object RequestVerificationForWindowAsync(IntPtr hwnd,[MarshalAs(UnmanagedType.HString)] string message,ref Guid iid);
 }
 internal static async Task<int> Verify(IntPtr hwnd,string message){
  var check=UserConsentVerifier.CheckAvailabilityAsync();
  while(check.Status==AsyncStatus.Started)await Task.Delay(100);
  if(check.GetResults()!=UserConsentVerifierAvailability.Available)return -1;
  var verifier=(IVerifier)WindowsRuntimeMarshal.GetActivationFactory(typeof(UserConsentVerifier));
  var iid=typeof(IAsyncOperation<UserConsentVerificationResult>).GUID;
  var op=(IAsyncOperation<UserConsentVerificationResult>)verifier.RequestVerificationForWindowAsync(hwnd,message,ref iid);
  while(op.Status==AsyncStatus.Started)await Task.Delay(100);
  return op.GetResults()==UserConsentVerificationResult.Verified?1:0;
 }
}
