package es.iria.caderno;
import java.util.*;
import java.security.*;
import java.text.Normalizer;
import javax.crypto.*;
import javax.crypto.spec.*;
import static java.nio.charset.StandardCharsets.UTF_8;
final class Format {
 static byte[] join(byte[]... parts){
 int n=0;for(byte[] p:parts)n+=p.length;byte[] b=new byte[n];n=0;
 for(byte[] p:parts){System.arraycopy(p,0,b,n,p.length);n+=p.length;}return b;}
 static byte[] cut(byte[] b,int i,int j){return Arrays.copyOfRange(b,i,j);}
 static Cipher cipher(int mode,byte[] h,String pass)throws Exception{
 if(pass.isEmpty())throw new GeneralSecurityException();
 PBEKeySpec p=new PBEKeySpec(Normalizer.normalize(pass,Normalizer.Form.NFC).toCharArray(),cut(h,8,24),600000,256);
 byte[] key=SecretKeyFactory.getInstance("PBKDF2WithHmacSHA256").generateSecret(p).getEncoded();p.clearPassword();
 Cipher c=Cipher.getInstance("AES/GCM/NoPadding");
 c.init(mode,new SecretKeySpec(key,"AES"),new GCMParameterSpec(128,h,24,12));
 Arrays.fill(key,(byte)0);c.updateAAD(h,0,24);return c;
 }
 static byte[] encrypt(byte[] data,String pass)throws Exception{
 if(pass.length()<12)throw new GeneralSecurityException();
 byte[] r=new byte[28];new SecureRandom().nextBytes(r);
 byte[] h=join("MOUCHO01".getBytes(UTF_8),r);
 byte[] b=cipher(Cipher.ENCRYPT_MODE,h,pass).doFinal(data);
 return join(h,cut(b,b.length-16,b.length),cut(b,0,b.length-16));
 }
 static byte[] open(byte[] data,String pass)throws Exception{
 if(data.length<=52||!"MOUCHO01".equals(new String(data,0,8,UTF_8)))throw new GeneralSecurityException();
 return cipher(Cipher.DECRYPT_MODE,data,pass).doFinal(join(cut(data,52,data.length),cut(data,36,52)));
 }
}
