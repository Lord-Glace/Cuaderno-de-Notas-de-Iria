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
 static byte[] plain(byte[] data)throws Exception{return join("CURUXA01".getBytes(UTF_8),MessageDigest.getInstance("SHA-256").digest(data),data);}
 static byte[] open(byte[] data,String pass,boolean cloud)throws Exception{
 String magic=new String(data,0,8,UTF_8);
 if(magic.equals("MOUCHO01"))return cipher(Cipher.DECRYPT_MODE,data,pass).doFinal(join(cut(data,52,data.length),cut(data,36,52)));
 if(!cloud&&magic.equals("CURUXA01")&&MessageDigest.isEqual(data,plain(cut(data,40,data.length))))return cut(data,40,data.length);
 throw new GeneralSecurityException();
 }
}
