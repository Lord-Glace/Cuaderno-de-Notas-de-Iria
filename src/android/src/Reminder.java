package es.iria.caderno;
import android.app.*;
import android.content.*;
import android.os.Build;
import java.time.*;
import java.util.Iterator;
import org.json.JSONObject;

public final class Reminder extends BroadcastReceiver {
 static final String CHANNEL="calendar", FIRE="es.iria.caderno.REMIND";
 static final int FLAGS=PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT;
 static boolean exact(Context c){
  return Build.VERSION.SDK_INT<31||c.getSystemService(AlarmManager.class).canScheduleExactAlarms();
 }
 static boolean enabled(Context c){
  NotificationManager n=c.getSystemService(NotificationManager.class);
  NotificationChannel ch=n.getNotificationChannel(CHANNEL);
  return n.areNotificationsEnabled()&&(ch==null||ch.getImportance()!=NotificationManager.IMPORTANCE_NONE);
 }
 static String text(String locale,boolean title){
  if("eu".equals(locale))return title?"Egutegia":"Egutegian ohar bat duzu. Sakatu ikusteko.";
  if("ca".equals(locale))return title?"Calendari":"Tens una anotació al calendari. Toca per veure-la.";
  if("es".equals(locale))return title?"Calendario":"Tienes una anotación en el calendario. Toca para verla.";
  return title?"Calendario":"Tes unha anotación no calendario. Toca para vela.";
 }
 static void notifyDay(Context c,String lang,String date){
  if(!enabled(c))return;
  NotificationManager n=c.getSystemService(NotificationManager.class);
  n.createNotificationChannel(new NotificationChannel(CHANNEL,text(lang,true),NotificationManager.IMPORTANCE_DEFAULT));
  Intent open=new Intent(c,Main.class).setAction(FIRE).putExtra("date",date)
   .addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP);
  PendingIntent tap=PendingIntent.getActivity(c,date.hashCode(),open,FLAGS);
  Notification note=new Notification.Builder(c,CHANNEL).setSmallIcon(android.R.drawable.ic_dialog_info)
   .setContentTitle(text(lang,true)+" · Iria").setContentText(LocalDate.parse(date).format(java.time.format.DateTimeFormatter.ofPattern("dd/MM/yyyy"))+" · "+text(lang,false))
   .setContentIntent(tap).setVisibility(Notification.VISIBILITY_PRIVATE)
   .setCategory(Notification.CATEGORY_REMINDER).setAutoCancel(true).build();
  n.notify(date,1,note);
 }
 static synchronized void schedule(Context c,long fired)throws Exception{
  String stored=Cloud.secret(c,"iria.book",null);
  if(stored.isEmpty())return;
  JSONObject db=new JSONObject(stored).getJSONObject("db");
  JSONObject times=db.optJSONObject("reminders"),notes=db.optJSONObject("calendar");
  long now=System.currentTimeMillis(),next=Long.MAX_VALUE;
  ZoneId zone=ZoneId.systemDefault();
  java.util.List<String> due=new java.util.ArrayList<>();
  if(times!=null&&notes!=null)for(Iterator<String> it=times.keys();it.hasNext();){
   String key=it.next();
   if(notes.optString(key,"").trim().isEmpty())continue;
   try{
    String value=times.getString(key);
    LocalDateTime alarmTime=LocalDateTime.parse(value.contains("T")?value:key+"T"+value);
    long at=alarmTime.atZone(zone).toInstant().toEpochMilli();
    if(at>now)next=Math.min(next,at);
    else if(at==fired&&alarmTime.toLocalDate().equals(LocalDate.now(zone)))due.add(key);
   }catch(DateTimeException ignored){}
  }
  AlarmManager am=c.getSystemService(AlarmManager.class);
  Intent alarm=new Intent(c,Reminder.class).setAction(FIRE).putExtra("at",next);
  PendingIntent pi=PendingIntent.getBroadcast(c,19,alarm,FLAGS);
  if(next==Long.MAX_VALUE)am.cancel(pi);
  else{
   boolean precise=exact(c);
   if(precise)try{am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,next,pi);}
   catch(SecurityException e){precise=false;}
   if(!precise)am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,next,pi);
  }
  for(String day:due)notifyDay(c,db.optString("locale"),day);
 }
 public void onReceive(Context c,Intent intent){
  PendingResult result=goAsync();
  new Thread(()->{
   try{schedule(c,FIRE.equals(intent.getAction())?intent.getLongExtra("at",0):0);}
   catch(Exception e){android.util.Log.w("Iria","Reminder unavailable");}
   finally{result.finish();}
  }).start();
 }
}
