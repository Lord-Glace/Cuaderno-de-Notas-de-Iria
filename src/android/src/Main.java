package es.iria.caderno;
import android.app.*;
import android.content.*;
import android.os.*;
import android.view.*;
import android.webkit.*;
import android.print.*;
import java.util.*;
import java.io.*;
import org.json.*;
import static java.nio.charset.StandardCharsets.UTF_8;
public class Main extends Activity {
 WebView w;String task,pending,pass;
 java.util.concurrent.ExecutorService worker=java.util.concurrent.Executors.newSingleThreadExecutor();
 protected void onCreate(Bundle b){
 super.onCreate(b);
 getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
 // Resize the native container. WebView padding does not constrain fixed HTML elements.
 android.widget.FrameLayout frame=new android.widget.FrameLayout(this);
 frame.setBackgroundColor(0xff101c29);
 w=new WebView(this);
 frame.addView(w,new android.widget.FrameLayout.LayoutParams(-1,-1));
 if(Build.VERSION.SDK_INT>=30){
 getWindow().setDecorFitsSystemWindows(false);
 getWindow().setStatusBarColor(android.graphics.Color.TRANSPARENT);
 getWindow().setNavigationBarColor(android.graphics.Color.TRANSPARENT);
 frame.setOnApplyWindowInsetsListener((v,i)->{
 android.graphics.Insets bars=i.getInsetsIgnoringVisibility(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
 android.graphics.Insets keyboard=i.getInsets(WindowInsets.Type.ime());
 v.setPadding(Math.max(bars.left,keyboard.left),Math.max(bars.top,keyboard.top),
              Math.max(bars.right,keyboard.right),Math.max(bars.bottom,keyboard.bottom));
 return WindowInsets.CONSUMED;
 });
 }
 setContentView(frame);
 frame.requestApplyInsets();
 WebSettings s=w.getSettings();s.setJavaScriptEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);s.setBlockNetworkLoads(true);s.setSaveFormData(false);
 w.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
 w.setWebViewClient(new WebViewClient(){public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest r){return true;}});
 w.setWebChromeClient(new WebChromeClient());
 w.addJavascriptInterface(new Bridge(),"Iria");
 w.setVisibility(View.INVISIBLE);
 gate=new android.widget.Button(this);
 gate.setTextColor(0xffffffff);gate.setBackgroundColor(0xff06695e);gate.setAllCaps(false);
 gate.setOnClickListener(v->authenticate());
 frame.addView(gate,new android.widget.FrameLayout.LayoutParams(-2,-2,Gravity.CENTER));
 }
 android.widget.Button gate;
 boolean loaded,unlocked,active,credential,cancelled;
 CancellationSignal attempt;
 String label(String gl,String es,String eu,String ca){
  String l=getSharedPreferences("lock",0).getString("locale","gl");
  return "es".equals(l)?es:"eu".equals(l)?eu:"ca".equals(l)?ca:gl;
 }
 String appTitle(){return label("Caderno de Notas de Iria","Cuaderno de Notas de Iria","Iriaren nota-koadernoa","Quadern de notes de l’Iria");}
 String appliedLocale;
 void localizeTitle(String locale){
  if(locale.equals(appliedLocale))return;
  setTitle(appTitle());
  if(Build.VERSION.SDK_INT>=28)setTaskDescription(new ActivityManager.TaskDescription(appTitle(),getApplicationInfo().icon,0xff101c29));
  else setTaskDescription(new ActivityManager.TaskDescription(appTitle()));
  android.content.pm.PackageManager pm=getPackageManager();
  try{
   for(String code:new String[]{locale,"gl","es","eu","ca"}){
    ComponentName component=new ComponentName(this,getPackageName()+".Launcher_"+code);
    boolean desired=locale.equals(code);
    int current=pm.getComponentEnabledSetting(component);
    boolean active=current==1||(current==0&&code.equals("gl"));
    if(active!=desired)pm.setComponentEnabledSetting(component,desired?1:2,android.content.pm.PackageManager.DONT_KILL_APP);
   }
   appliedLocale=locale;
  }catch(RuntimeException ignored){}
 }
 void reveal(){
  if(!active||!unlocked||isDestroyed())return;
  if(!loaded){loaded=true;w.loadUrl("file:///android_asset/index.html");}
  gate.setVisibility(View.GONE);w.setVisibility(View.VISIBLE);
  w.evaluateJavascript("if(typeof soon==='function')soon(800)",null);
  if(returnInstall){returnInstall=false;if(getPackageManager().canRequestPackageInstalls())install();}
 }
 void success(CancellationSignal id){
  if(attempt!=id||isDestroyed())return;
  attempt=null;unlocked=true;reveal();
 }
 void fallback(CancellationSignal id){
  if(attempt!=id)return;
  attempt=null;id.cancel();
  if(!active)return;
  Intent challenge=getSystemService(KeyguardManager.class).createConfirmDeviceCredentialIntent(appTitle(),null);
  if(challenge!=null){credential=true;try{startActivityForResult(challenge,83);}catch(ActivityNotFoundException e){credential=false;}}
 }
 void authenticate(){
  if(!active||credential||unlocked||attempt!=null)return;
  if(!getSystemService(KeyguardManager.class).isDeviceSecure()){
   gate.setText(label("Configura o bloqueo do móbil","Configura el bloqueo del móvil","Konfiguratu mugikorraren blokeoa","Configura el bloqueig del mòbil"));
   gate.setOnClickListener(v->{try{startActivity(new Intent(android.provider.Settings.ACTION_SECURITY_SETTINGS));}catch(ActivityNotFoundException ignored){}});
   return;
  }
  gate.setOnClickListener(v->authenticate());
  gate.setText(label("Desbloquear","Desbloquear","Desblokeatu","Desbloqueja"));
  CancellationSignal id=new CancellationSignal();attempt=id;
  try{if(Build.VERSION.SDK_INT>=28)modern(id);else legacy(id);}catch(RuntimeException e){fallback(id);}
 }
 @android.annotation.TargetApi(28)
 void modern(CancellationSignal id){
  android.hardware.biometrics.BiometricPrompt.Builder b=new android.hardware.biometrics.BiometricPrompt.Builder(this).setTitle(appTitle());
  if(Build.VERSION.SDK_INT>=30)b.setAllowedAuthenticators(android.hardware.biometrics.BiometricManager.Authenticators.BIOMETRIC_STRONG|android.hardware.biometrics.BiometricManager.Authenticators.DEVICE_CREDENTIAL);
  else if(Build.VERSION.SDK_INT==29)b.setDeviceCredentialAllowed(true);
  else b.setNegativeButton("PIN",getMainExecutor(),(d,i)->fallback(id));
  b.build().authenticate(id,getMainExecutor(),new android.hardware.biometrics.BiometricPrompt.AuthenticationCallback(){
   public void onAuthenticationSucceeded(android.hardware.biometrics.BiometricPrompt.AuthenticationResult result){success(id);}
   public void onAuthenticationError(int code,CharSequence message){
    if(attempt!=id)return;
    if(code==android.hardware.biometrics.BiometricPrompt.BIOMETRIC_ERROR_CANCELED||code==android.hardware.biometrics.BiometricPrompt.BIOMETRIC_ERROR_USER_CANCELED||code==13)attempt=null;else fallback(id);
   }
  });
 }
 void legacy(CancellationSignal id){
  android.hardware.fingerprint.FingerprintManager m=getSystemService(android.hardware.fingerprint.FingerprintManager.class);
  if(m==null||!m.isHardwareDetected()||!m.hasEnrolledFingerprints()){fallback(id);return;}
  gate.setText(label("Usa a pegada ou toca para usar o PIN","Usa la huella o toca para usar el PIN","Erabili hatz-marka edo sakatu PINa erabiltzeko","Fes servir l’empremta o toca per fer servir el PIN"));
  gate.setOnClickListener(v->fallback(id));
  m.authenticate(null,id,0,new android.hardware.fingerprint.FingerprintManager.AuthenticationCallback(){
   public void onAuthenticationSucceeded(android.hardware.fingerprint.FingerprintManager.AuthenticationResult result){success(id);}
   public void onAuthenticationError(int c,CharSequence s){fallback(id);}
  },null);

 }
 public void onBackPressed(){if(!unlocked){moveTaskToBack(true);return;}w.evaluateJavascript("back()",v->{if(!"true".equals(v))moveTaskToBack(true);});}
 void result(String kind,String data,String rev){runOnUiThread(()->{if(!isDestroyed())w.evaluateJavascript("receive("+JSONObject.quote(kind)+","+JSONObject.quote(data)+","+JSONObject.quote(rev)+")",null);});}
 void syncResult(boolean auto,String kind,String data,String rev){
  if(!auto){result(kind,data,rev);return;}
  runOnUiThread(()->{if(!isDestroyed())w.evaluateJavascript("autoResult("+JSONObject.quote(kind)+","+JSONObject.quote(data)+","+JSONObject.quote(rev)+")",null);});
 }
 void error(Exception e){result("error",e instanceof Cloud.HttpError?"HTTP "+((Cloud.HttpError)e).status:e instanceof java.security.GeneralSecurityException?"key":"", "");}
 String secret(String key,String value)throws Exception{return Cloud.secret(this,"iria."+key,value);}
 boolean returnInstall=false;
 void info(String code){runOnUiThread(()->{if(!isDestroyed())w.evaluateJavascript("updateNotice("+JSONObject.quote(code)+")",null);});}
 void install(){
 try{
 if(!Update.valid(this,Update.target(this)))throw new SecurityException();
 if(!getPackageManager().canRequestPackageInstalls()){
 returnInstall=true;
 startActivity(new Intent(android.provider.Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,android.net.Uri.parse("package:"+getPackageName())));
 return;
 }
 startActivity(new Intent(Intent.ACTION_VIEW).setDataAndType(Update.URI,Update.APK).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
 SharedPreferences prefs=getSharedPreferences("updates",0);
 prefs.edit().putString("launched",prefs.getString("staged","")).apply();
 }catch(Exception e){returnInstall=false;info("error");}
 }
 protected void onResume(){
  super.onResume();active=true;
  if(unlocked)reveal();
  else if(cancelled){cancelled=false;gate.setOnClickListener(v->authenticate());gate.setText(label("Desbloquear","Desbloquear","Desblokeatu","Desbloqueja"));}
  else authenticate();
 }
 protected void onStop(){
  unlocked=false;
  CancellationSignal old=attempt;attempt=null;if(old!=null)old.cancel();
  super.onStop();
 }
 final Runnable protect=()->getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
 protected void onPause(){
 active=false;w.setVisibility(View.INVISIBLE);gate.setVisibility(View.VISIBLE);
 if(w!=null){w.removeCallbacks(protect);w.evaluateJavascript("if(typeof leaveSync==='function')leaveSync()",null);}
 protect.run();super.onPause();
 }

 protected void onNewIntent(Intent i){
  super.onNewIntent(i);setIntent(i);w.evaluateJavascript("openReminder()",null);
 }
 void reminderMsg(String name){runOnUiThread(()->{if(!isDestroyed())w.evaluateJavascript("toast(t("+JSONObject.quote(name)+"))",null);});}
 public void onRequestPermissionsResult(int code,String[] permissions,int[] results){
  super.onRequestPermissionsResult(code,permissions,results);
  if(code==56&&!Reminder.enabled(this))reminderMsg("Notificaciones desactivadas");
 }
 class Bridge{
 @JavascriptInterface public void lockLanguage(String l){
  if(l!=null&&l.matches("gl|es|ca|eu")){getSharedPreferences("lock",0).edit().putString("locale",l).apply();runOnUiThread(()->localizeTitle(l));}
 }
 @JavascriptInterface public String takeDay(){
  Intent i=getIntent();if(!Reminder.FIRE.equals(i.getAction()))return "";
  String date=i.getStringExtra("date");i.removeExtra("date");return date==null?"":date;
 }
 @JavascriptInterface public boolean precise(){return Reminder.exact(Main.this);}
 @JavascriptInterface public boolean notifications(){return Reminder.enabled(Main.this);}
 @JavascriptInterface public void alarmSettings(boolean exact){
  runOnUiThread(()->{try{
   Intent settings=exact?new Intent("android.settings.REQUEST_SCHEDULE_EXACT_ALARM",android.net.Uri.parse("package:"+getPackageName())):
    new Intent(android.provider.Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(android.provider.Settings.EXTRA_APP_PACKAGE,getPackageName());
   startActivity(settings);
  }catch(Exception e){reminderMsg("Error");}});
 }
 @JavascriptInterface public void permission(){
  runOnUiThread(()->{
   if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)
    requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},56);
   else if(!Reminder.enabled(Main.this))reminderMsg("Notificaciones desactivadas");
  });
 }
 @JavascriptInterface public void reschedule(){
  try{Reminder.schedule(Main.this,0);}catch(Exception e){reminderMsg("No se pudo programar el aviso");}
 }

 @JavascriptInterface public void captureOnce(){runOnUiThread(()->{
 if(!hasWindowFocus()||isFinishing()||isDestroyed())return;
 w.removeCallbacks(protect);
 getWindow().clearFlags(WindowManager.LayoutParams.FLAG_SECURE);
 w.postDelayed(protect,60000);
 });}

 @JavascriptInterface public void updates(boolean manual){
 worker.execute(()->{try{
 boolean available=Update.check(Main.this,manual);
 if(available)info("offer");else if(manual)info("current");
 }catch(Exception e){if(manual)info("error");}});
 }
 @JavascriptInterface public void installUpdate(){runOnUiThread(()->install());}

 @JavascriptInterface public String previous(String s){try{return secret("prior",s.isEmpty()?null:s);}catch(Exception e){return "";}}
 @JavascriptInterface public String load(){try{return secret("book",null);}catch(Exception e){return "!";}}
 @JavascriptInterface public boolean save(String value){try{secret("book",value);return true;}catch(Exception e){return false;}}
 @JavascriptInterface public void github(int page){
 String[] pages={"https://github.com/signup","https://github.com/settings/personal-access-tokens/new?name=Iria-Android&contents=write","https://github.com/new?name=Cuaderno-Data&visibility=private","https://github.com/settings/personal-access-tokens/new?name=Iria-Inicio&expires_in=1","https://github.com/login/device","https://github.com/apps/cuaderno-de-notas-de-iria/installations/new"};
 if(page>=0&&page<pages.length)runOnUiThread(()->{try{startActivity(new Intent(Intent.ACTION_VIEW,android.net.Uri.parse(pages[page])));}catch(Exception e){error(e);}});
 }
 @JavascriptInterface public String login(){return getSharedPreferences("account",0).getString("login","");}
 @JavascriptInterface public boolean remembered(){try{return !secret("syncKey",null).isEmpty();}catch(Exception e){return false;}}
 @JavascriptInterface public boolean connected(){try{return !secret("token",null).isEmpty();}catch(Exception e){return false;}}
 @JavascriptInterface public void forget(){worker.execute(()->{try{secret("syncKey","");secret("token","");getSharedPreferences("account",0).edit().clear().commit();result("done","","");}catch(Exception e){error(e);}});}
 @JavascriptInterface public void print(String course){runOnUiThread(()->((PrintManager)getSystemService(PRINT_SERVICE)).print(course,w.createPrintDocumentAdapter(course+".pdf"),null));}
 @JavascriptInterface public void file(String op,String body,String pw){runOnUiThread(()->{
 boolean read=op.startsWith("read");
 if(!op.equals("template")&&!op.equals("readTemplate")&&(pw.isEmpty()||(!read&&pw.length()<12))){result("error","key","");return;}task=op;pending=body;pass=pw;
 Intent i=new Intent(read?Intent.ACTION_OPEN_DOCUMENT:Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType(read?"*/*":"application/octet-stream");
 if(!read)i.putExtra(Intent.EXTRA_TITLE,"Iria"+(op.equals("template")?".iria":op.equals("group")?".moucho":".curuxa"));
 try{startActivityForResult(i,42);}catch(Exception e){error(e);}
 });}

 JSONObject oauth(String path,JSONObject body)throws Exception{
  JSONObject r=new JSONObject(Cloud.text(Cloud.request("https://github.com/login/"+path,null,body.put("client_id","Iv23lifrRpBskYydlmEV").toString(),false)));
  if(r.has("access_token"))r.put("until",System.currentTimeMillis()+1000L*r.getInt("expires_in")-120000);
  return r;
 }
 String currentToken()throws Exception{
  String raw=secret("token",null);
  if(!raw.startsWith("{"))return raw;
  JSONObject r=new JSONObject(raw);
  if(r.getLong("until")<=System.currentTimeMillis()){
   r=oauth("oauth/access_token",new JSONObject().put("grant_type","refresh_token").put("refresh_token",r.getString("refresh_token")));
   r.getString("access_token");r.getString("refresh_token");secret("token",r.toString());
  }
  return r.getString("access_token");
 }
 JSONObject deviceSession;long deadline;int delay;
 @JavascriptInterface public void deviceStart(){worker.execute(()->{try{
  deviceSession=oauth("device/code",new JSONObject());delay=1000*Math.max(5,deviceSession.optInt("interval",5));
  deadline=System.currentTimeMillis()+1000L*deviceSession.getInt("expires_in");
  result("device",deviceSession.getString("user_code"),""+delay);
 }catch(Exception e){result("deviceError","","");}});}
 @JavascriptInterface public void devicePoll(String code){worker.execute(()->{try{
  if(deviceSession==null||!deviceSession.getString("user_code").equals(code))return;
  if(System.currentTimeMillis()>=deadline)throw new IOException();
  JSONObject r=oauth("oauth/access_token",new JSONObject().put("device_code",deviceSession.getString("device_code")).put("grant_type","urn:ietf:params:oauth:grant-type:device_code"));
  String err=r.optString("error");
  if(err.equals("slow_down"))delay+=5000;
  if(err.equals("authorization_pending")||err.equals("slow_down")){
   runOnUiThread(()->w.evaluateJavascript("window.deviceRetry&&deviceRetry("+delay+")",null));return;}
  deviceSession=null;
  String token=r.getString("access_token");
  JSONObject user=Cloud.github(Cloud.ROOT+"user",token);
  String login=user.getString("login"),name=login+"/Cuaderno-Data";
  JSONObject repo=Cloud.github(Cloud.ROOT+"repos/"+name,token);
  if(!repo.getBoolean("private")||repo.getBoolean("fork")||!repo.getString("full_name").equalsIgnoreCase(name)||repo.getJSONObject("owner").getLong("id")!=user.getLong("id"))throw new IOException();
  secret("syncKey","");secret("token",r.toString());getSharedPreferences("account",0).edit().putString("login",login).commit();
  result("connected",login,"");
 }catch(Exception e){result("deviceError","","");}});}
 @JavascriptInterface public void sync(String op,String token,String pw,String body,String base){
 boolean auto=op.equals("auto");
 worker.execute(()->{try{
 String t=token.isEmpty()?currentToken():token.trim();
 if(t.isEmpty())throw new IOException();
 JSONObject user=Cloud.github(Cloud.ROOT+"user",t);
 String login=user.getString("login");
 if(!login.matches("[a-zA-Z0-9-]+"))throw new IOException();
 if(op.equals("create")&&(!base.isEmpty()&&!login.equalsIgnoreCase(base)||token.trim().isEmpty())){syncResult(auto,"error","creation","");return;}
 String name=login+"/Cuaderno-Data";
 JSONObject repo;
 try{repo=Cloud.github(Cloud.ROOT+"repos/"+name,t);}
 catch(Cloud.HttpError e){
 if(e.status!=404)throw e;
 if(op.equals("connect")){syncResult(auto,"missing",login,"");return;}
 if(!op.equals("create"))throw e;
 JSONObject init=new JSONObject().put("name","Cuaderno-Data").put("private",true).put("auto_init",true);
 try{repo=new JSONObject(Cloud.text(Cloud.request(Cloud.ROOT+"user/repos",t,init.toString(),false)));}
 catch(Cloud.HttpError fail){if(fail.status!=422&&fail.status!=403)throw fail;syncResult(auto,"error","creation","");return;}
 }
 if(!repo.getBoolean("private")||repo.getBoolean("fork")||!repo.getString("full_name").equalsIgnoreCase(name)||repo.getJSONObject("owner").getLong("id")!=user.getLong("id")){syncResult(auto,"error","private","");return;}
 String api=Cloud.ROOT+"repositories/"+repo.getLong("id");
 String file=api+"/contents/cuaderno.curuxa";
 if(op.equals("create")){syncResult(auto,"created",login,"");return;}
 if(op.equals("connect")){secret("syncKey","");secret("token",t);getSharedPreferences("account",0).edit().putString("login",login).commit();syncResult(auto,"connected",login,"");return;}
 if(!login.equals(getSharedPreferences("account",0).getString("login","")))throw new IOException();
 JSONObject meta=null;
 try{meta=Cloud.github(file,t);}catch(Cloud.HttpError e){if(e.status!=404)throw e;}
 String sha=meta==null?"":meta.getString("sha");
 if(!sha.isEmpty()&&!sha.matches("[0-9a-f]{40,64}"))throw new IOException();
 if(!auto&&!op.equals("sync")&&!op.equals("remember"))throw new IOException();
 String password=pw.isEmpty()?secret("syncKey",null):pw;
 if(password.length()<12)throw new java.security.GeneralSecurityException();
 boolean dirty=base.startsWith("+");
 String known=base.substring(1);
 if(meta==null&&!known.isEmpty()){syncResult(auto,"error","missingRemote","");return;}
 if(auto&&!dirty&&meta!=null&&known.equals(sha)){syncResult(true,"push","",sha);return;}
 if(meta!=null){
 byte[] raw="base64".equals(meta.optString("encoding"))?Base64.getMimeDecoder().decode(meta.getString("content")):Cloud.request(api+"/git/blobs/"+sha,t,null,true);
 String remote=Cloud.text(Format.open(raw,password));
 if(op.equals("remember"))secret("syncKey",password);
 if(remote.equals(body)||(!dirty&&known.equals(sha))){syncResult(auto,"push","",sha);return;}
 if(!known.equals(sha)){syncResult(auto,dirty?"conflict":"download",remote,sha);return;}
 }
 byte[] bytes=Format.encrypt(body.getBytes(UTF_8),password);
 if(bytes.length>20000000)throw new IOException();
 JSONObject change=new JSONObject().put("message","Iria").put("content",Base64.getEncoder().encodeToString(bytes));
 if(meta!=null)change.put("sha",sha);
 JSONObject out=new JSONObject(Cloud.text(Cloud.request(file,t,change.toString(),false)));
 if(op.equals("remember"))secret("syncKey",password);
 syncResult(auto,"push","",out.getJSONObject("content").getString("sha"));
 }catch(Exception e){if(auto)syncResult(true,"error",e instanceof java.security.GeneralSecurityException?"key":"offline","");else error(e);}});
 }
 }
 protected void onActivityResult(int code,int status,Intent i){
 super.onActivityResult(code,status,i);
 if(code==83){if(credential&&status==RESULT_OK)unlocked=true;else cancelled=true;credential=false;reveal();return;}
 if(code!=42)return;
 final String op=task,data=pending,pw=pass;task=pending=pass=null;
 if(status!=RESULT_OK||i==null||op==null){result("cancel","","");return;}
 worker.execute(()->{try{
 if(op.startsWith("read")){
 byte[] raw=Cloud.read(getContentResolver().openInputStream(i.getData()));
 if(op.equals("read")||op.equals("readGroup"))raw=Format.open(raw,pw);
 else if(!op.equals("readTemplate"))throw new IOException();
 result(op,Cloud.text(raw),"");
 }else{
 byte[] bytes=data.getBytes(UTF_8);
 if(op.equals("group")||op.equals("book"))bytes=Format.encrypt(bytes,pw);
 else if(!op.equals("template"))throw new IOException();
 try(OutputStream stream=getContentResolver().openOutputStream(i.getData(),"wt")){stream.write(bytes);}
 result("done","","");
 }
 }catch(Exception e){error(e);}});
 }
}
