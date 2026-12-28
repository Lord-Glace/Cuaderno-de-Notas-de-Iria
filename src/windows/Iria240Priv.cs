using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Collections.Generic;

[assembly: System.Reflection.AssemblyVersion("2.4.0.0")][assembly: System.Reflection.AssemblyFileVersion("2.4.0.0")][assembly: System.Reflection.AssemblyDescription("Cuaderno de Notas de Iria")][assembly: System.Reflection.AssemblyTitle("Cuaderno de Notas de Iria")][assembly: System.Reflection.AssemblyProduct("Cuaderno de Notas de Iria")] public class Book {
 public string title; public bool directTen;
 public string[] cols,weights;
 public string[][] rows,notes;
 public bool[][] direct; public bool[] included;
}
public class GroupData {
 public string name;
 public Book[] terms; public Dictionary<string,string> calendar;
 [System.Web.Script.Serialization.ScriptIgnore] public string file;
 public override string ToString(){return name;}
}
partial class Notes:Form {
 CheckBox scale=new CheckBox(); DataGridView g=new DataGridView();
 TextBox title=new TextBox();
 GroupData group;
 ComboBox groups=new ComboBox();
 DataGridView summary=new DataGridView();
 Button[] tabs=new Button[5];
 FlowLayoutPanel tools=new FlowLayoutPanel();
 Label tip;
 int term;
 decimal?[] totals;
 string folder;
 string[] labels={"1.ª evaluación","2.ª evaluación","3.ª evaluación","Nota final","Calendario"};
 Label state=new Label(),status=new Label();
 Color ink=Color.FromArgb(29,51,75),green=Color.FromArgb(5,108,94),mint=Color.FromArgb(219,245,236);
 string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CuadernoNotas","actual.json");
 JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=67108864};
 bool busy=true,dirty=false;
 string Loc(string gl,string es,string eu,string ca){return new[]{gl,es,eu,ca}[language];}
 public class LastView {
 public string file;public int tab,x,y,w,h,top,left;public bool max;
 }
 string ViewPath(){return Path.Combine(folder,"vista.txt");}
 void Remember(){
 if(group==null)return;
 var view=term==3?summary:g;
 Rectangle r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
 var v=new LastView{file=Path.GetFileName(group.file),tab=term,x=r.X,y=r.Y,w=r.Width,h=r.Height,max=WindowState==FormWindowState.Maximized,top=view.FirstDisplayedScrollingRowIndex,left=view.HorizontalScrollingOffset};
 File.WriteAllText(ViewPath(),json.Serialize(v));
 }
 void ResumeView(){
 if(group==null||!File.Exists(ViewPath()))return;
 try{
 var v=json.Deserialize<LastView>(File.ReadAllText(ViewPath()));
 var screen=Screen.FromRectangle(new Rectangle(v.x,v.y,Math.Max(1,v.w),Math.Max(1,v.h))).WorkingArea;
 int w=Math.Min(screen.Width,Math.Max(MinimumSize.Width,v.w)),h=Math.Min(screen.Height,Math.Max(MinimumSize.Height,v.h));
 Bounds=new Rectangle(Math.Max(screen.Left,Math.Min(v.x,screen.Right-w)),Math.Max(screen.Top,Math.Min(v.y,screen.Bottom-h)),w,h);
 if(v.max)WindowState=FormWindowState.Maximized;
 var selected=groups.Items.Cast<GroupData>().FirstOrDefault(d=>Path.GetFileName(d.file)==v.file);
 if(selected==null)return;
 ActivateGroup(selected);Switch(Math.Max(0,Math.Min(4,v.tab)));
 var view=term==3?summary:g;
 if(v.top>=0&&v.top<view.RowCount&&!view.Rows[v.top].Frozen)view.FirstDisplayedScrollingRowIndex=v.top;
 if(v.left>0&&term!=3)view.HorizontalScrollingOffset=v.left;
 }catch{}
 }
 string BackupRoot(){return Path.Combine(folder,"Copias");}
 string BackupFolder(){return Path.Combine(BackupRoot(),Path.GetFileNameWithoutExtension(group.file));}
 void Snapshot(DateTime date){
 string dir=BackupFolder();Directory.CreateDirectory(dir);
 string ext=Path.GetExtension(group.file);
 string dest=Path.Combine(dir,date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+ext);
 string temp=dest+"."+Guid.NewGuid()+".tmp";
 try{
 File.Copy(group.file,temp);
 if(!File.ReadAllBytes(temp).SequenceEqual(File.ReadAllBytes(group.file)))throw new IOException();
 if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
 }finally{if(File.Exists(temp))File.Delete(temp);}
 foreach(string f in Directory.GetFiles(dir,"????-??-??"+ext).OrderByDescending(x=>x,StringComparer.Ordinal).Skip(15)){
 DateTime dt;
 if(DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))File.Delete(f);
 }
 }
 bool backupFailed;
 void SaveLocal(){
 Write(group.file);ModifiedCloud();
 try{Snapshot(DateTime.Today);backupFailed=false;}
 catch{if(!backupFailed){backupFailed=true;Notice(Loc("Os cambios gardáronse, pero fallou a copia automática.","Los cambios se guardaron, pero falló la copia automática.","Aldaketak gorde dira, baina ezin izan da kopia automatikoa egin.","S’han desat els canvis, però ha fallat la còpia automàtica."));}}
 }
 public class Bundle {
 public string format,locale,theme,selected;public Dictionary<string,string> calendar,reminders;
 public int tab;
 public List<Entry> items=new List<Entry>();
 }
 public class Entry{public string id,day;public GroupData data;}
 const string Ext=".moucho";
 string ExportTitle(){return Loc("Exportar caderno","Exportar cuaderno","Esportatu koadernoa","Exporta el quadern");}
 string ImportTitle(){return Loc("Importar caderno","Importar cuaderno","Inportatu koadernoa","Importa el quadern");}
 string Previous(){return Path.Combine(folder,"Anteriores");}
 static void VerifyBundle(Bundle b){
 if(b==null||b.format!="Curuxa-1"||b.items==null||b.items.Any(x=>x==null)||!b.items.Any(x=>x.day=="")||b.tab<0||b.tab>4||
 !new[]{"gl","es","eu","ca"}.Contains(b.locale)||!new[]{"claro","oscuro","negro"}.Contains(b.theme))throw new InvalidDataException();
 var names=new HashSet<string>();
 foreach(var entry in b.items){
 Guid guid;DateTime dt;
 if(!Guid.TryParseExact(entry.id,"N",out guid)||guid.ToString("N")!=entry.id||!names.Add(entry.id+"/"+entry.day)||
 (entry.day!=""&&!DateTime.TryParseExact(entry.day,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt)))throw new InvalidDataException();
 var d=entry.data;
 if(d==null||string.IsNullOrWhiteSpace(d.name)||d.terms==null||d.terms.Length!=3)throw new InvalidDataException();
 foreach(var t in d.terms){
 if(t==null||t.cols==null||t.cols.Length<1||t.cols.Length>1000||t.rows==null||t.rows.Length<1||t.rows.Length!=d.terms[0].rows.Length||
 t.rows.Any(r=>r==null||r.Length!=t.cols.Length+1)||t.weights==null||t.weights.Length!=t.cols.Length||t.included!=null&&t.included.Length!=t.cols.Length||
 t.notes!=null&&(t.notes.Length!=t.rows.Length||t.notes.Any(r=>r==null||r.Length!=t.cols.Length+1)))throw new InvalidDataException();
 }}
 if(!names.Contains(b.selected+"/")||b.items.Where(x=>x.day!="").GroupBy(x=>x.id).Any(z=>z.Count()>15))throw new InvalidDataException();
 }
 string[] ActiveFiles(){return Directory.GetFiles(folder,"*"+Ext).Where(x=>Path.GetExtension(x).Equals(Ext,StringComparison.OrdinalIgnoreCase)).ToArray();}
 Bundle Pack(){
 if(sharedDays==null)throw new InvalidDataException();
 var b=new Bundle{format="Curuxa-1",locale=codes[language],theme=themeCodes[mode.SelectedIndex],calendar=new Dictionary<string,string>(sharedDays),reminders=alarmTimes.Where(x=>sharedDays.ContainsKey(x.Key)).ToDictionary(x=>x.Key,x=>x.Value),tab=term};
 var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(string file in ActiveFiles()){
 string key=Path.GetFileNameWithoutExtension(file),id=Guid.NewGuid().ToString("N");map.Add(key,id);
 var d=FromBackup(file);d.calendar=null;
 if(String.IsNullOrWhiteSpace(d.name))d.name=groups.Items.Cast<GroupData>().First(x=>x.file==file).name;
 b.items.Add(new Entry{id=id,day="",data=d});
 if(file==group.file)b.selected=id;
 }
 if(Directory.Exists(BackupRoot()))foreach(var dir in Directory.GetDirectories(BackupRoot())){
 string id;if(!map.TryGetValue(Path.GetFileName(dir),out id))id=Guid.NewGuid().ToString("N");
 foreach(var file in Directory.GetFiles(dir,"????-??-??"+Ext)){
 b.items.Add(new Entry{id=id,day=Path.GetFileNameWithoutExtension(file),data=FromBackup(file)});
 }}
 VerifyBundle(b);return b;
 }
 static byte[] HashData(byte[] data){using(var h=System.Security.Cryptography.SHA256.Create())return h.ComputeHash(data);}
 static void AtomicBytes(string dest,byte[] bytes){
 string tmp=dest+"."+Guid.NewGuid()+".tmp";
 try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
 if(!File.ReadAllBytes(tmp).SequenceEqual(bytes))throw new IOException();
 if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void SaveBundle(string dest,Bundle b){
 VerifyBundle(b);
 byte[] bytes=System.Text.Encoding.UTF8.GetBytes(json.Serialize(b));
 if(bytes.Length>134217728)throw new InvalidDataException();
 vault.Save(dest,bytes,true);
 }
 static byte[] ReadTransfer(string path){
 using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
 long length=stream.Length;
 if(length<1||length>134218000)throw new InvalidDataException();
 using(var reader=new BinaryReader(stream)){
 byte[] data=reader.ReadBytes((int)length);
 if(data.Length!=length)throw new InvalidDataException();
 return data;
 }
 }
 }
 static string ReadTemplateFile(string path){
 using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
 if(stream.Length<1||stream.Length>134217728)throw new InvalidDataException();
 using(var reader=new StreamReader(stream,new System.Text.UTF8Encoding(false,true),true))return reader.ReadToEnd();
 }
 }
 Bundle ReadBundle(string src){
 
 byte[] raw=ReadTransfer(src),bytes;
 if(raw.Length<53||System.Text.Encoding.ASCII.GetString(raw,0,8)!="MOUCHO01")throw new InvalidDataException();
 if(vault.Matches(raw))bytes=vault.Open(raw);
 else while(true){
 string password=Password(false,true);if(password==null)return null;
 try{using(var key=new Moucho(password,raw))bytes=key.Open(raw);break;}
 catch(System.Security.Cryptography.CryptographicException){Notice(Wrong());}
 }
 var b=json.Deserialize<Bundle>(new System.Text.UTF8Encoding(false,true).GetString(bytes));VerifyBundle(b);return b;
 }
 void ExportAll(){
 if(!Flush())return;
 using(var f=new SaveFileDialog{Title=ExportTitle(),DefaultExt="curuxa",Filter="Curuxa (*.curuxa)|*.curuxa",OverwritePrompt=false,FileName="Iria-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".curuxa"}){
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 string dest=f.FileName;if(!dest.EndsWith(".curuxa",StringComparison.OrdinalIgnoreCase))dest+=".curuxa";
 if(!ConfirmFile(dest))return;
 try{SaveBundle(dest,Pack());status.Text=Loc("Caderno exportado","Cuaderno exportado","Koadernoa esportatu da","Quadern exportat")+" · "+dest;}
 catch{Notice(Loc("Non se puido exportar o caderno completo.","No se pudo exportar el cuaderno completo.","Ezin izan da koaderno osoa esportatu.","No s’ha pogut exportar el quadern sencer."));}
 }}
 string Pending(){return Path.Combine(folder,".curuxa-pending");}
 string[] Managed(string root){
 return Directory.GetFiles(root).Where(x=>Path.GetExtension(x).Equals(Ext,StringComparison.OrdinalIgnoreCase)||new[]{"idioma.txt","tema.txt","vista.txt",AgendaName,AlarmFile}.Contains(Path.GetFileName(x))).ToArray();
 }
 void MoveData(string src,string dest){
 foreach(var f in Managed(src))File.Move(f,Path.Combine(dest,Path.GetFileName(f)));
 if(Directory.Exists(Path.Combine(src,"Copias")))Directory.Move(Path.Combine(src,"Copias"),Path.Combine(dest,"Copias"));
 }
 void Rollback(){
 string transaction=Pending();if(!Directory.Exists(transaction))return;
 string old=Path.Combine(transaction,"old");
 if(File.Exists(Path.Combine(transaction,"install"))){
 string abandoned=Path.Combine(transaction,"incomplete");Directory.CreateDirectory(abandoned);
 MoveData(folder,abandoned);
 File.Delete(Path.Combine(transaction,"install"));
 }
 MoveData(old,folder);
 Directory.Move(transaction,Path.Combine(folder,".interrupted-"+Guid.NewGuid()));
 }
 void ApplyBundle(Bundle b){
 VerifyBundle(b);
 Directory.CreateDirectory(Previous());
 string backup=Path.Combine(Previous(),"Iria-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".curuxa");
 SaveBundle(backup,Pack());
 var saved=ReadBundle(backup);if(saved==null)throw new InvalidDataException();
 string stage=Path.Combine(folder,".prepare-"+Guid.NewGuid());
 string incoming=Path.Combine(stage,"new");
 Directory.CreateDirectory(incoming);Directory.CreateDirectory(Path.Combine(stage,"old"));
 var incomingDays=b.calendar??MergeDays(b.items.Where(x=>x.day=="").Select(x=>x.data));
 WriteAgenda(incoming,incomingDays);
 var incomingTimes=b.reminders??new Dictionary<string,string>();
 vault.Save(Path.Combine(incoming,AlarmFile),Encoding.UTF8.GetBytes(json.Serialize(incomingTimes)),false);
 foreach(var e in b.items){
 if(e.day=="")e.data.calendar=null;
 string dir=e.day==""?incoming:Path.Combine(incoming,"Copias",e.id);
 Directory.CreateDirectory(dir);
 string dest=Path.Combine(dir,(e.day==""?e.id:e.day)+Ext);
 var contents=System.Text.Encoding.UTF8.GetBytes(json.Serialize(e.data));
 vault.Save(dest,contents,false);
 if(FromBackup(dest).name!=e.data.name)throw new InvalidDataException();
 }
 File.WriteAllText(Path.Combine(incoming,"idioma.txt"),b.locale);
 File.WriteAllText(Path.Combine(incoming,"tema.txt"),b.theme);
 Directory.Move(stage,Pending());
 string old=Path.Combine(Pending(),"old");
 try{
 MoveData(folder,old);
 File.WriteAllText(Path.Combine(Pending(),"install"),"1");
 MoveData(Path.Combine(Pending(),"new"),folder);
 Directory.Move(Pending(),stage);
 }catch{Rollback();throw;}
 // Discard only the managed duplicates already preserved in the verified previous archive.
 try{
 foreach(string file in Managed(Path.Combine(stage,"old")))File.Delete(file);
 string copies=Path.Combine(stage,"old","Copias");
 if(Directory.Exists(copies))foreach(string dir in Directory.GetDirectories(copies)){
 if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
 foreach(string file in Directory.GetFiles(dir,"????-??-??"+Ext))File.Delete(file);
 if(!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
 }
 if(Directory.Exists(copies)&&!Directory.EnumerateFileSystemEntries(copies).Any())Directory.Delete(copies);
 Directory.Delete(Path.Combine(stage,"new"));Directory.Delete(Path.Combine(stage,"old"));Directory.Delete(stage);
 }catch{}
 alarmTimes=incomingTimes;sharedDays=incomingDays;calendarHistory=new History();groups.Items.Clear();histories.Clear();group=null;dirty=false;
 foreach(var e in b.items.Where(x=>x.day=="")){
 e.data.file=Path.Combine(folder,e.id+Ext);groups.Items.Add(e.data);
 }
 lang.SelectedIndex=Array.IndexOf(order,Array.IndexOf(codes,b.locale));
 mode.SelectedIndex=Array.IndexOf(themeCodes,b.theme);
 ActivateGroup(b.items.First(x=>x.id==b.selected&&x.day=="").data);Switch(b.tab);
 try{Remember();}catch{}
 status.Text=Loc("Caderno importado","Cuaderno importado","Koadernoa inportatu da","Quadern importat");
 ModifiedCloud();if(!applying)Notice(Loc("Copia anterior gardada en","Copia anterior guardada en","Aurreko kopia hemen gorde da","Còpia anterior desada a")+"\n"+backup);
 }
 void ImportAll(){
 if(!Flush())return;
 using(var f=new OpenFileDialog{Title=ImportTitle(),Filter="Curuxa (*.curuxa)|*.curuxa"}){
 if(Directory.Exists(Previous()))f.CustomPlaces.Add(Previous());
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 try{
 var b=ReadBundle(f.FileName);if(b==null)return;
 string msg=Loc("Substituiranse os grupos, as notas, as observacións e as copias automáticas deste equipo. Antes gardarase o caderno actual. Queres continuar?",
 "Se sustituirán todos los grupos, notas, observaciones y copias automáticas de este equipo. Antes se guardará el cuaderno actual. ¿Quieres continuar?",
 "Ordenagailu honetako talde, nota, ohar eta kopia automatiko guztiak ordeztuko dira. Aurretik, oraingo koadernoa gordeko da. Jarraitu nahi duzu?",
 "Se substituiran tots els grups, les notes, les observacions i les còpies automàtiques d’aquest equip. Abans es desarà el quadern actual. Vols continuar?");
 if(!Ask(Path.GetFileName(f.FileName)+"\n"+groups.Items.Count+" → "+b.items.Count(x=>x.day=="")+" "+Loc("grupos","grupos","talde","grups")+"\n\n"+msg,ImportTitle()))return;
 ApplyBundle(b);
 }catch{Notice(Loc("Non se puido importar o caderno. Comproba o ficheiro, a edición e o espazo libre.","No se pudo importar el cuaderno. Comprueba el archivo, la edición y el espacio disponible.","Ezin izan da koadernoa inportatu. Egiaztatu fitxategia, edizioa eta leku librea.","No s’ha pogut importar el quadern. Comprova el fitxer, l’edició i l’espai disponible."));}
 }}

 string RestoreTitle(){return Loc("Restaurar copia","Restaurar copia","Leheneratu kopia","Restaura una còpia");}
 GroupData FromBackup(string f){return OpenEncrypted(f,false);}
 void RestoreCopy(){
 if(!Flush())return;
 try{
 using(var f=new Form{Text=RestoreTitle(),ClientSize=new Size(500,400),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,Font=Font,BackColor=BackColor,ForeColor=ink,MaximizeBox=false,MinimizeBox=false}){
 var hint=new Label{Left=18,Top=15,Width=466,Height=54,Text=Loc("A copia abrirase como un grupo novo. O grupo actual conservarase.","La copia se abrirá como un grupo nuevo. El grupo actual se conservará.","Kopia talde berri gisa irekiko da. Oraingo taldea mantenduko da.","La còpia s’obrirà com un grup nou. Es conservarà el grup actual.")};
 var select=new ComboBox{Left=18,Top=70,Width=464,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=surface,ForeColor=ink};
 var list=new ListBox{Left=18,Top=110,Width=464,Height=215,BackColor=surface,ForeColor=ink};
 var cancel=new Button{Text=T("Cancelar"),Left=180,Top=340,Width=110,Height=38,DialogResult=DialogResult.Cancel};
 var ok=new Button{Text=RestoreTitle(),Left=300,Top=340,Width=182,Height=38,DialogResult=DialogResult.OK,Enabled=false,Tag=true};
 f.Controls.AddRange(new Control[]{hint,select,list,cancel,ok});StyleButtons(f);TitleColor(f);f.CancelButton=cancel;
 var choices=new List<string[]>();int initial=0;
 if(Directory.Exists(BackupRoot()))foreach(var dir in Directory.GetDirectories(BackupRoot())){
 var files=Directory.GetFiles(dir,"????-??-??"+Path.GetExtension(group.file)).OrderByDescending(x=>x,StringComparer.Ordinal).ToArray();
 if(files.Length==0)continue;
 var live=groups.Items.Cast<GroupData>().FirstOrDefault(x=>Path.GetFileNameWithoutExtension(x.file)==Path.GetFileName(dir));
 string name=live==null?Loc("Grupo eliminado","Grupo eliminado","Ezabatutako taldea","Grup eliminat"):live.name;
 if(live==null)try{name+=" · "+FromBackup(files[0]).name;}catch{}
 if(live==group)initial=choices.Count;
 choices.Add(files);select.Items.Add(name);
 }
 if(choices.Count==0){Notice(Loc("Aínda non hai copias.","Aún no hay copias.","Oraindik ez dago kopiarik.","Encara no hi ha còpies."));return;}
 list.SelectedIndexChanged+=(o,e)=>ok.Enabled=list.SelectedIndex>=0;
 select.SelectedIndexChanged+=(o,e)=>{list.Items.Clear();foreach(var file in choices[select.SelectedIndex])list.Items.Add(File.GetLastWriteTime(file).ToString("dd/MM/yyyy   HH:mm"));list.SelectedIndex=0;};
 select.SelectedIndex=initial;
 if(f.ShowDialog(this)!=DialogResult.OK||list.SelectedIndex<0)return;
 var chosen=choices[select.SelectedIndex][list.SelectedIndex];
 var data=FromBackup(chosen);
 data.name=(data.name??"")+" · "+Path.GetFileNameWithoutExtension(chosen);
 NewGroup(data);
 }}catch{Notice(T("No se pudo abrir la copia."));}
 }
 string NoteTitle(){return Loc("Observacións","Observaciones","Oharrak","Observacions");}
 void NoteEvents(DataGridView grid){
 grid.CellPainting+=(o,e)=>{
 if(e.RowIndex<0||e.ColumnIndex<0||String.IsNullOrEmpty(grid[e.ColumnIndex,e.RowIndex].ToolTipText))return;
 e.Paint(e.CellBounds,DataGridViewPaintParts.All);
 int x=e.CellBounds.Right-2,y=e.CellBounds.Top+1;
 e.Graphics.FillPolygon(Brushes.DarkOrange,new[]{new Point(x-10,y),new Point(x,y),new Point(x,y+10)});e.Handled=true;
 };
 grid.CellMouseClick+=(o,e)=>{
 if(e.Button!=MouseButtons.Right||e.RowIndex<0||e.ColumnIndex<0)return;
 bool fin=grid==summary;
 if(fin&&e.ColumnIndex!=0||!fin&&(e.RowIndex<3||e.ColumnIndex==1||e.ColumnIndex>=g.ColumnCount-1))return;
 if(!g.EndEdit())return;
 var cell=grid[e.ColumnIndex,e.RowIndex];
 int index=fin?(int)grid.Rows[e.RowIndex].Tag:e.RowIndex-3;
 string caption=Convert.ToString(grid[0,e.RowIndex].Value);
 if(e.ColumnIndex>0)caption+=" · "+V(e.ColumnIndex,0);
 string updated=EditObservation(caption,cell.ToolTipText);
 if(updated==null||updated==cell.ToolTipText)return;
 cell.ToolTipText=updated;grid.InvalidateCell(cell);
  if(fin){foreach(var b in group.terms){NormalizeNotes(b);b.notes[index][0]=cell.ToolTipText;}Auto();}
 else Changed();
 };
 }
 string EditObservation(string caption,string original){
  using(var f=new Form{Text=NoteTitle()+" · "+caption,ClientSize=new Size(492,297),StartPosition=FormStartPosition.CenterParent,Font=Font,BackColor=BackColor,ForeColor=ink,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 var box=new TextBox{Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,MaxLength=Math.Max(4000,original.Length),Text=original,Left=15,Top=15,Width=462,Height=212,BackColor=surface,ForeColor=ink};
 var del=new Button{Text=Loc("Eliminar","Eliminar","Ezabatu","Elimina"),Left=15,Top=241,Width=110,Height=38,Visible=!String.IsNullOrWhiteSpace(original)};
 var cancel=new Button{Text=T("Cancelar"),Left=218,Top=241,Width=125,Height=38,DialogResult=DialogResult.Cancel};
 var ok=new Button{Text=Loc("Gardar","Guardar","Gorde","Desa"),Left=352,Top=241,Width=125,Height=38,Tag=true,DialogResult=DialogResult.OK};
 del.Click+=(sender,args)=>{box.Clear();f.DialogResult=DialogResult.OK;};
 f.Controls.AddRange(new Control[]{box,del,cancel,ok});f.CancelButton=cancel;StyleButtons(f);TitleColor(f);
 del.UseVisualStyleBackColor=false;del.BackColor=del.FlatAppearance.BorderColor=Color.Firebrick;del.ForeColor=Color.White;
 del.FlatAppearance.MouseOverBackColor=Color.FromArgb(196,42,49);del.FlatAppearance.MouseDownBackColor=Color.DarkRed;
 return f.ShowDialog(this)==DialogResult.OK?box.Text.Trim():null;
 }}
  static void NormalizeNotes(Book d){
 if(d.notes==null||d.notes.Length!=d.rows.Length)Array.Resize(ref d.notes,d.rows.Length);
 for(int i=0;i<d.rows.Length;i++)if(d.notes[i]==null||d.notes[i].Length!=d.cols.Length+1)Array.Resize(ref d.notes[i],d.cols.Length+1);
 }

 string GradeTitle(){return new[]{"Cualificación","Calificación","Kalifikazioa","Qualificació"}[language];}
 string[] Grades(){return new[]{
 new[]{"Insuficiente","Suficiente","Ben","Notable","Sobresaliente"},
 new[]{"Insuficiente","Suficiente","Bien","Notable","Sobresaliente"},
 new[]{"Gutxiegi","Nahikoa","Ongi","Oso ongi","Bikain"},
 new[]{"Insuficient","Suficient","Bé","Notable","Excel·lent"}}[language];}
 static readonly string[] lightBg={"#FFD9D9","#FFDEC0","#FFF0A1","#C7F4D6","#CFE5FF"};
 static readonly string[] lightFg={"#961C2A","#934100","#725500","#116536","#144D9E"};
 static readonly string[] darkBg={"#511921","#50280C","#403600","#103924","#102F55"};
 static readonly string[] darkFg={"#FFACB0","#FFB878","#FFE579","#84EBAC","#91C6FF"};
 void Grade(DataGridViewCell cell,decimal? score,bool bad){
 int index=bad||score<0||score>10?-2:!score.HasValue?-1:score<5?0:score<6?1:score<7?2:score<9?3:4;
 cell.Value=index==-2?T("Revisar"):index==-1?"—":Grades()[index];
 bool dark=mode.SelectedIndex>0;
 var bg=index==-2?errorColor:index<0?surface:ColorTranslator.FromHtml((dark?darkBg:lightBg)[index]);
 var fg=index<0?ink:ColorTranslator.FromHtml((dark?darkFg:lightFg)[index]);
 cell.Style.SelectionBackColor=cell.Style.BackColor=bg;
 cell.Style.SelectionForeColor=cell.Style.ForeColor=fg;
 }
 class Template{
 public string format="Iria-1";
 public string[] cols,weights;
 public bool[] included;
 public bool directTen;
 }
 string TemplateJson(){
 var d=Get();
 return json.Serialize(new Template{cols=d.cols,weights=d.weights,included=d.included,directTen=d.directTen});
 }
 Book MapTemplate(string content){
 Template t=json.Deserialize<Template>(content);
 if(t==null||t.format!="Iria-1"||t.cols==null||t.cols.Length==0||t.cols.Length>1000||t.weights==null||t.included==null||t.weights.Length!=t.cols.Length||t.included.Length!=t.cols.Length||t.cols.Any(x=>x==null)||t.weights.Any(x=>x==null))throw new InvalidDataException();
 var d=Get();var rows=d.rows.Select(r=>new string[t.cols.Length+1]).ToArray();
 for(int i=0;i<rows.Length;i++)rows[i][0]=d.rows[i][0];
 var comments=rows.Select(r=>new string[r.Length]).ToArray();for(int i=0;i<rows.Length;i++)comments[i][0]=d.notes[i][0];
 bool same=d.cols.SequenceEqual(t.cols);
 for(int j=0;j<d.cols.Length;j++){
 if(!d.rows.Any(r=>!String.IsNullOrWhiteSpace(r[j+1]))&&!d.notes.Any(r=>!String.IsNullOrWhiteSpace(r[j+1])))continue;
 int dest=j;
 if(!same){
 string name=d.cols[j].Trim();
 Func<string,bool> match=x=>String.Equals(x.Trim(),name,StringComparison.OrdinalIgnoreCase);
 if(name==""||d.cols.Count(match)!=1||t.cols.Count(match)!=1)return null;
 dest=Array.FindIndex(t.cols,x=>match(x));
 }
 for(int i=0;i<rows.Length;i++){rows[i][dest+1]=d.rows[i][j+1];comments[i][dest+1]=d.notes[i][j+1];}
 }
 d.cols=t.cols;d.weights=t.weights;d.included=t.included;d.directTen=t.directTen;d.rows=rows;d.notes=comments;return d;
 }
 string TemplateFilter(){return new[]{"Modelo","Plantilla","Txantiloia","Plantilla"}[language]+" (*.iria)|*.iria";}
 void SaveTemplate(){
 if(term>=3||!g.EndEdit())return;
 using(var f=new SaveFileDialog{Title=T("Guardar plantilla"),Filter=TemplateFilter(),DefaultExt="iria",OverwritePrompt=false}){
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 string file=f.FileName;if(!file.EndsWith(".iria",StringComparison.OrdinalIgnoreCase))file+=".iria";
 if(!ConfirmFile(file))return;
 try{
 string tmp=file+"."+Guid.NewGuid()+".tmp";
 try{File.WriteAllText(tmp,TemplateJson());if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}
 finally{if(File.Exists(tmp))File.Delete(tmp);}
 status.Text=new[]{"Modelo gardado","Plantilla guardada","Txantiloia gorde da","Plantilla desada"}[language]+" · "+Path.GetFileName(file);
 }catch{Notice(new[]{"Non se puido gardar o modelo.","No se pudo guardar la plantilla.","Ezin izan da txantiloia gorde.","No s’ha pogut desar la plantilla."}[language]);}
 }}
 void LoadTemplate(){
 if(term>=3||!g.EndEdit())return;
 using(var f=new OpenFileDialog{Title=T("Cargar plantilla"),Filter=TemplateFilter()}){
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 Book d;
 try{d=MapTemplate(ReadTemplateFile(f.FileName));}
 catch{Notice(new[]{"O modelo non é válido.","La plantilla no es válida.","Txantiloia ez da baliozkoa.","La plantilla no és vàlida."}[language]);return;}
 if(d==null){Notice(new[]{"Hai actividades con notas que non se poden identificar polo nome. Usa o modelo nunha avaliación baleira.","Hay actividades con notas que no se pueden identificar por nombre. Usa la plantilla en una evaluación vacía.","Ezin dira nota duten jarduera batzuk izenaren bidez identifikatu. Erabili txantiloia ebaluazio huts batean.","Hi ha activitats amb notes que no es poden identificar pel nom. Fes servir la plantilla en una avaluació buida."}[language]);return;}
 string prompt=new[]{"Queres substituír as actividades e os pesos desta avaliación? Conservaranse o alumnado e as notas. Os totais poden cambiar.","¿Sustituir las actividades y los pesos de esta evaluación? Se conservarán los alumnos y sus notas. Los totales pueden cambiar.","Ebaluazio honetako jarduerak eta pisuak ordeztu nahi dituzu? Ikasleak eta notak mantenduko dira. Guztizkoak alda daitezke.","Vols substituir les activitats i els pesos d’aquesta avaluació? Es conservaran els alumnes i les notes. Els totals poden canviar."}[language];
 if(Ask(labels[term]+" · "+Path.GetFileName(f.FileName)+"\n\n"+prompt))Set(d,true);
 }}

 int N {get{return g.ColumnCount-3;}}
 Book Fresh(){return new Book{title=T("1.ª evaluación"),cols=new[]{T("Examen"),T("Trabajo"),T("Tareas"),T("Participación")},weights=new[]{"50","25","15","10"},rows=Enumerable.Range(0,12).Select(i=>new string[5]).ToArray()};}
 Button Btn(FlowLayoutPanel p,string s,Action a,bool main=false){
 var b=new Button{Tag=main,Text=s,AutoSize=true,Height=35,FlatStyle=FlatStyle.Flat,BackColor=main?green:Color.White,ForeColor=main?Color.White:ink,Margin=new Padding(0,3,7,3),Padding=new Padding(5,1,5,1)};
 b.FlatAppearance.BorderColor=Color.LightGray;b.Click+=(o,e)=>{g.EndEdit();a();};b.Paint+=(sender,e)=>{
 if(!b.Enabled&&main){
 e.Graphics.Clear(green);
 TextRenderer.DrawText(e.Graphics,b.Text,b.Font,b.ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 }else if(!b.Enabled&&mode.SelectedIndex>0){
 using(var bg=new SolidBrush(surface))e.Graphics.FillRectangle(bg,1,1,b.Width-2,b.Height-2);
 TextRenderer.DrawText(e.Graphics,b.Text,b.Font,b.ClientRectangle,Color.FromArgb(142,150,150),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 }};
 p.Controls.Add(b);captions[b]=s;return b;
 }

 ComboBox mode=new ComboBox();
 readonly string[] themeCodes={"claro","oscuro","negro"};
 bool translatingTheme;
 void ThemeNames(){
 int selected=Math.Max(0,mode.SelectedIndex);
 translatingTheme=true;
 try{
 mode.BeginUpdate();mode.Items.Clear();
 mode.Items.AddRange(new string[][]{new[]{"Claro","Escuro","Negro"},new[]{"Claro","Oscuro","Negro"},new[]{"Argia","Iluna","Beltza"},new[]{"Clar","Fosc","Negre"}}[language]);
 mode.AccessibleName=language==2?"Gaia":"Tema";
 mode.SelectedIndex=selected;
 }finally{mode.EndUpdate();translatingTheme=false;}
 }
 Color surface,band,errorColor,accent,warning,border;
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
 void TitleColor(Form f){try{int value=mode.SelectedIndex>0?1:0;if(DwmSetWindowAttribute(f.Handle,20,ref value,4)!=0)DwmSetWindowAttribute(f.Handle,19,ref value,4);}catch{}}
 void StyleButtons(Control root){
 foreach(Control c in root.Controls){
 var b=c as Button;
 if(b!=null){
 bool main=object.Equals(b.Tag,true)||b==tabs[term];
 b.FlatStyle=FlatStyle.Flat;b.BackColor=main?green:surface;b.ForeColor=main?Color.White:ink;
 b.FlatAppearance.BorderColor=main?green:border;
 b.FlatAppearance.MouseOverBackColor=main?Color.FromArgb(7,128,112):band;
 if(object.Equals(b.Tag,"red")){
 b.UseVisualStyleBackColor=false;b.BackColor=b.FlatAppearance.BorderColor=Color.Firebrick;b.ForeColor=Color.White;
 b.FlatAppearance.MouseOverBackColor=Color.FromArgb(196,42,49);b.FlatAppearance.MouseDownBackColor=Color.DarkRed;
 }
 }else if(c is Panel)StyleButtons(c);
 }}
 void Theme(){
 bool d=mode.SelectedIndex>0,black=mode.SelectedIndex==2;
 ink=d?Color.FromArgb(232,239,249):Color.FromArgb(29,51,75);
 BackColor=d?Color.FromArgb(16,23,35):Color.FromArgb(244,247,251);ForeColor=ink;
 surface=d?Color.FromArgb(28,39,55):Color.White;
 band=d?Color.FromArgb(45,63,84):Color.FromArgb(221,233,246);
 border=d?Color.FromArgb(67,84,104):Color.FromArgb(212,224,233);
 mint=d?Color.FromArgb(18,73,71):Color.FromArgb(219,245,236);
 accent=d?Color.FromArgb(95,231,201):green;
 warning=d?Color.FromArgb(255,199,119):Color.SaddleBrown;
 errorColor=d?Color.FromArgb(120,49,61):Color.MistyRose;
 if(black){
 BackColor=surface=Color.Black;
 ForeColor=ink=Color.FromArgb(224,228,228);
 band=Color.FromArgb(17,21,21);border=Color.FromArgb(52,59,59);
 mint=Color.FromArgb(0,44,37);accent=Color.FromArgb(97,222,193);
 warning=Color.FromArgb(255,195,104);errorColor=Color.FromArgb(97,23,36);
 }
 mode.BackColor=surface;mode.ForeColor=ink;
 lang.BackColor=surface;lang.ForeColor=ink;groups.BackColor=surface;groups.ForeColor=ink;
 StyleButtons(this);TitleColor(this);
 foreach(var grid in new[]{g,summary}){
 grid.BackgroundColor=surface;grid.GridColor=border;
 var firstGray=Color.FromArgb(22,22,22);var secondGray=Color.FromArgb(39,39,39);
 // The three setup rows reverse the stripe parity in the activity grid.
 grid.DefaultCellStyle.BackColor=black?(grid==g?secondGray:firstGray):surface;grid.DefaultCellStyle.ForeColor=ink;
 grid.DefaultCellStyle.SelectionBackColor=black?Color.FromArgb(17,78,97):d?Color.FromArgb(44,98,142):Color.FromArgb(180,222,244);
 grid.DefaultCellStyle.SelectionForeColor=ink;
 grid.ColumnHeadersDefaultCellStyle.BackColor=black?Color.FromArgb(9,30,29):Color.FromArgb(29,51,75);
 grid.AlternatingRowsDefaultCellStyle.BackColor=black?(grid==g?firstGray:secondGray):d?Color.FromArgb(33,46,64):Color.FromArgb(246,249,252);
 }
 summary.Columns[4].DefaultCellStyle.BackColor=mint;
 if(group!=null){
 for(int i=0;i<3;i++)g.Rows[i].DefaultCellStyle.BackColor=band;
 if(term>=3)Display();else Changed(false);
 }
 }

 
 ComboBox lang=new ComboBox();
 Dictionary<Button,string> captions=new Dictionary<Button,string>();
 Dictionary<string,string> translations=new Dictionary<string,string>{
 {"Eliminar alumno","Eliminar alumno"},
 {"Cuaderno de Notas de Iria","Caderno de Notas de Iria"},
{"CUADERNO DE NOTAS DE IRIA","CADERNO DE NOTAS DE IRIA"},
{"1.ª evaluación","1.ª avaliación"},
{"2.ª evaluación","2.ª avaliación"},
{"3.ª evaluación","3.ª avaliación"},
{"Examen","Exame"},
{"Trabajo","Traballo"},
{"Tareas","Tarefas"},
{"+ Nuevo grupo","+ Novo grupo"},
{"Eliminar grupo","Eliminar grupo"},
{"Renombrar","Cambiar o nome"},
{"← Deshacer","← Desfacer"},
{"Rehacer →","Refacer →"},
{"+ Actividad","+ Actividade"},
{"Quitar actividad","Eliminar actividade"},
{"Selecciona un alumno. Debe quedar al menos uno.","Selecciona un alumno. Debe quedar polo menos un."},
{"¿Eliminar este alumno y sus notas de las tres evaluaciones?","Queres eliminar este alumno e as súas notas das tres avaliacións?"},
{"Las notas ya ponderadas están en puntos (0,2 aporta 0,2). Sin marcar, se leen en décimas (2 aporta 0,2).","Introducir as notas xa ponderadas en puntos. Sen marcar, usa décimas (2 décimas = 0,2 puntos)."},
{"Modo oscuro","Modo escuro"},
{"No se pudo guardar. ¿Salir sin guardar?","Non se puido gardar. Queres saír sen gardar?"},
{"No se pudo guardar la preferencia de color.","Non se puido gardar o tema escollido."},
{"No se pudo leer el grupo ","Non se puido ler o grupo "},
{"No se pudo importar la tabla anterior. El archivo original se conserva.","Non se puido importar a táboa anterior. Consérvase o ficheiro orixinal."},
{"Escribe un nombre de grupo nuevo.","Escribe un nome de grupo que non estea en uso."},
{"¿Quieres eliminar el grupo «","Queres eliminar o grupo «"},
{"» y las notas de sus tres evaluaciones?\n\nEsta acción no se puede deshacer. Las copias exportadas se conservarán.","» e as notas das súas tres avaliacións?\n\nEsta acción non se pode desfacer. Conservaranse as copias exportadas."},
{"Para eliminar el grupo, escribe su nombre exacto","Para eliminar o grupo, escribe o nome tal e como aparece aquí"},
{"No se pudo completar la eliminación. ","Non se puido eliminar o grupo. "},
{"Grupo nuevo","Grupo novo"},
{"No se pudo guardar un grupo vacío. El grupo original se conserva.","Non se puido gardar un grupo baleiro. Consérvase o grupo orixinal."},
{"Renombrar grupo","Cambiar o nome do grupo"},
{"No se pudo guardar el nombre.","Non se puido gardar o nome."},
{"Nombre del grupo","Nome do grupo"},
{"Cambio rehecho","Cambio refeito"},
{"Cambio deshecho","Cambio desfeito"},
{" y guardado"," e gardado"},
{"No se pudo guardar el cambio. Usa Guardar copia.","Non se puido gardar o cambio. Preme en «Gardar copia»."},
{"Pendiente","Pendente"},
{"   ·   Guardado automático por grupo","   ·   Gardado automático por grupo"},
{"Actividad","Actividade"},
{"Actividad ","Actividade "},
{"Ya ponderada","Xa ponderada"},
{"¿Quitar la última actividad y sus notas?","Queres eliminar a última actividade e as súas notas?"},
{"Ya ponderada (puntos)","Xa ponderada (puntos)"},
{"Ya ponderada (décimas)","Xa ponderada (décimas)"},
{"Revisa los pesos (0 a 100)","Revisa os pesos (0 a 100)"},
{"   ·   Sin ajustar a 100 %","   ·   Os pesos non suman o 100 %"},
{"Intro baja a la fila siguiente. Las casillas vacías no suman. Los cambios se guardan en este equipo.","Preme Intro para pasar á seguinte fila. As celas baleiras non contan. Os cambios gárdanse neste equipo."},
{"Guardado en este equipo   ·   Intro baja una fila. Las casillas vacías no suman.","Gardado neste equipo   ·   Preme Intro para pasar á seguinte fila. As celas baleiras non contan."},
{"No se pudo guardar automáticamente. Usa Guardar copia.","Non se puido gardar automaticamente. Preme en «Gardar copia»."},
{" (ya ponderada)"," (xa ponderada)"},
{"Grupo con las tres evaluaciones|*.json","Grupo coas tres avaliacións|*.json"},
{"Cuaderno de notas|*.json","Caderno de notas|*.json"},
{"No se pudo abrir la copia.","Non se puido abrir a copia."},
{"PDF guardado en ","PDF gardado en "},
{"No se pudo exportar el PDF. ","Non se puido exportar o PDF. "},
{"La pestaña está vacía.","A lapela está baleira."},
{"Media de las tres evaluaciones.","Media das tres avaliacións."},
{"Actividades ","Actividades "},
{". El total incluye todas.   ",". O total inclúe todas.   "},
{"* Nota ya ponderada en ","* Nota xa ponderada en "},
{"Página ","Páxina "},
{"Guardar copia","Gardar copia"},
{"Arrastra la cabecera de una actividad para moverla. Los nombres de los alumnos se comparten entre las tres evaluaciones.\nSin marcar, se aplica el peso a una nota sobre 10. Con «Ya ponderada», se usa la escala elegida debajo.","Para mover unha actividade, arrastra a cabeceira da columna. A lista do alumnado é a mesma nas tres avaliacións.\nMarca «Xa ponderada» se xa aplicaches a porcentaxe. Se non, introduce a nota sobre 10."},
{"Nota final = (1.ª evaluación + 2.ª evaluación + 3.ª evaluación) / 3.\nUna evaluación sin notas queda pendiente. Un cero escrito sí cuenta.","Nota final = (1.ª avaliación + 2.ª avaliación + 3.ª avaliación) / 3.\nSe falta a nota dalgunha avaliación, a media queda pendente. Se introduces un cero, conta para a media."}
 };
 string[] codes={"gl","es","eu","ca"};
 readonly int[] order={0,2,3,1}; int language=1;
 Dictionary<string,string[]> other=new Dictionary<string,string[]>{
 {"Cuaderno de Notas de Iria",new[]{"Iriaren nota-koadernoa","Quadern de notes de l’Iria"}},
{"CUADERNO DE NOTAS DE IRIA",new[]{"IRIAREN NOTA-KOADERNOA","QUADERN DE NOTES DE L’IRIA"}},
{"1.ª evaluación",new[]{"1. ebaluazioa","1a avaluació"}},
{"2.ª evaluación",new[]{"2. ebaluazioa","2a avaluació"}},
{"3.ª evaluación",new[]{"3. ebaluazioa","3a avaluació"}},
{"Examen",new[]{"Azterketa","Examen"}},
{"Trabajo",new[]{"Lana","Treball"}},
{"Tareas",new[]{"Zereginak","Tasques"}},
{"+ Nuevo grupo",new[]{"+ Talde berria","+ Grup nou"}},
{"Eliminar grupo",new[]{"Ezabatu taldea","Elimina el grup"}},
{"Renombrar",new[]{"Aldatu izena","Canvia el nom"}},
{"← Deshacer",new[]{"← Desegin","← Desfés"}},
{"Rehacer →",new[]{"Berregin →","Refés →"}},
{"+ Actividad",new[]{"+ Jarduera","+ Activitat"}},
{"Quitar actividad",new[]{"Ezabatu jarduera","Elimina l’activitat"}},
{"Selecciona un alumno. Debe quedar al menos uno.",new[]{"Hautatu ikasle bat. Gutxienez bat utzi behar da.","Selecciona un alumne. N’ha de quedar almenys un."}},
{"¿Eliminar este alumno y sus notas de las tres evaluaciones?",new[]{"Ikasle hau eta hiru ebaluazioetako notak ezabatu nahi dituzu?","Vols eliminar aquest alumne i les notes de les tres avaluacions?"}},
{"Las notas ya ponderadas están en puntos (0,2 aporta 0,2). Sin marcar, se leen en décimas (2 aporta 0,2).",new[]{"Sartu haztatutako notak puntutan. Markatu ezean, erabili hamarrenak (2 hamarren = 0,2 puntu).","Introdueix les notes ja ponderades en punts. Si no ho marques, fes servir dècimes (2 dècimes = 0,2 punts)."}},
{"Modo oscuro",new[]{"Modu iluna","Mode fosc"}},
{"No se pudo guardar. ¿Salir sin guardar?",new[]{"Ezin izan da gorde. Gorde gabe irten nahi duzu?","No s’ha pogut desar. Vols sortir sense desar?"}},
{"No se pudo guardar la preferencia de color.",new[]{"Ezin izan da hautatutako gaia gorde.","No s’ha pogut desar el tema triat."}},
{"No se pudo leer el grupo ",new[]{"Ezin izan da taldearen fitxategia irakurri: ","No s’ha pogut llegir el grup "}},
{"No se pudo importar la tabla anterior. El archivo original se conserva.",new[]{"Ezin izan da aurreko taula inportatu. Jatorrizko fitxategia ez da aldatu.","No s’ha pogut importar la taula anterior. Es conserva el fitxer original."}},
{"Escribe un nombre de grupo nuevo.",new[]{"Idatzi beste talde batek erabiltzen ez duen izena.","Escriu un nom de grup que encara no s’utilitzi."}},
{"¿Quieres eliminar el grupo «",new[]{"«","Vols eliminar el grup «"}},
{"» y las notas de sus tres evaluaciones?\n\nEsta acción no se puede deshacer. Las copias exportadas se conservarán.",new[]{"» taldea eta hiru ebaluazioetako notak ezabatu nahi dituzu?\n\nEzin da ekintza hau desegin. Esportatutako kopiak ez dira ezabatuko.","» i les notes de les tres avaluacions?\n\nAquesta acció no es pot desfer. Es conservaran les còpies exportades."}},
{"Para eliminar el grupo, escribe su nombre exacto",new[]{"Taldea ezabatzeko, idatzi izena hemen ageri den bezala","Per eliminar el grup, escriu-ne el nom exacte"}},
{"No se pudo completar la eliminación. ",new[]{"Ezin izan da taldea ezabatu. ","No s’ha pogut eliminar el grup. "}},
{"Grupo nuevo",new[]{"Talde berria","Grup nou"}},
{"No se pudo guardar un grupo vacío. El grupo original se conserva.",new[]{"Ezin izan da talde hutsa gorde. Jatorrizko taldea ez da aldatu.","No s’ha pogut desar un grup buit. Es conserva el grup original."}},
{"Renombrar grupo",new[]{"Aldatu taldearen izena","Canvia el nom del grup"}},
{"No se pudo guardar el nombre.",new[]{"Ezin izan da izena gorde.","No s’ha pogut desar el nom."}},
{"Nombre del grupo",new[]{"Taldearen izena","Nom del grup"}},
{"Cambio rehecho",new[]{"Aldaketa berregin","Canvi refet"}},
{"Cambio deshecho",new[]{"Aldaketa desegin","Canvi desfet"}},
{" y guardado",new[]{" eta gorde da"," i desat"}},
{"No se pudo guardar el cambio. Usa Guardar copia.",new[]{"Ezin izan da aldaketa gorde. Erabili «Gorde kopia».","No s’ha pogut desar el canvi. Fes servir «Desa una còpia»."}},
{"Pendiente",new[]{"Kalkulatu gabe","Pendent"}},
{"   ·   Guardado automático por grupo",new[]{"   ·   Talde bakoitza automatikoki gordetzen da","   ·   Els canvis de cada grup es desen automàticament"}},
{"Actividad",new[]{"Jarduera","Activitat"}},
{"Actividad ",new[]{"Jarduera ","Activitat "}},
{"Ya ponderada",new[]{"Haztatuta","Ja ponderada"}},
{"¿Quitar la última actividad y sus notas?",new[]{"Azken jarduera eta haren notak ezabatu nahi dituzu?","Vols eliminar l’última activitat i les notes corresponents?"}},
{"Ya ponderada (puntos)",new[]{"Haztatuta (puntutan)","Ja ponderada (punts)"}},
{"Ya ponderada (décimas)",new[]{"Haztatuta (hamarrenetan)","Ja ponderada (dècimes)"}},
{"Revisa los pesos (0 a 100)",new[]{"Egiaztatu pisuak (0–100)","Revisa els pesos (0–100)"}},
{"   ·   Sin ajustar a 100 %",new[]{"   ·   Batura ez da % 100","   ·   Els pesos no sumen el 100 %"}},
{"Intro baja a la fila siguiente. Las casillas vacías no suman. Los cambios se guardan en este equipo.",new[]{"Hurrengo errenkadara joateko, sakatu Sartu tekla. Gelaxka hutsak ez dira kontuan hartzen. Aldaketak ordenagailu honetan gordetzen dira.","Prem Retorn per passar a la fila següent. Les cel·les buides no compten. Els canvis es desen en aquest equip."}},
{"Guardado en este equipo   ·   Intro baja una fila. Las casillas vacías no suman.",new[]{"Gordeta   ·   Hurrengo errenkadara joateko, sakatu Sartu tekla. Gelaxka hutsak ez dira kontuan hartzen.","Desat en aquest equip   ·   Prem Retorn per passar a la fila següent. Les cel·les buides no compten."}},
{"No se pudo guardar automáticamente. Usa Guardar copia.",new[]{"Ezin izan da automatikoki gorde. Erabili «Gorde kopia».","No s’ha pogut desar automàticament. Fes servir «Desa una còpia»."}},
{" (ya ponderada)",new[]{" (haztatuta)"," (ja ponderada)"}},
{"Grupo con las tres evaluaciones|*.json",new[]{"Taldea eta hiru ebaluazioak|*.json","Grup amb les tres avaluacions|*.json"}},
{"Cuaderno de notas|*.json",new[]{"Nota-koadernoa|*.json","Quadern de notes|*.json"}},
{"No se pudo abrir la copia.",new[]{"Ezin izan da kopia ireki.","No s’ha pogut obrir la còpia."}},
{"PDF guardado en ",new[]{"PDFa hemen gorde da: ","PDF desat a "}},
{"No se pudo exportar el PDF. ",new[]{"Ezin izan da PDFa esportatu. ","No s’ha pogut exportar el PDF. "}},
{"La pestaña está vacía.",new[]{"Fitxa hutsik dago.","La pestanya és buida."}},
{"Media de las tres evaluaciones.",new[]{"Hiru ebaluazioen batezbestekoa.","Mitjana de les tres avaluacions."}},
{"Actividades ",new[]{"Jarduerak ","Activitats "}},
{". El total incluye todas.   ",new[]{". Guztizkoan jarduera guztiak hartu dira kontuan.   ",". El total les inclou totes.   "}},
{"* Nota ya ponderada en ",new[]{"* Haztatutako nota: ","* Nota ja ponderada en "}},
{"Página ",new[]{"Orrialdea ","Pàgina "}},
{"Guardar copia",new[]{"Gorde kopia","Desa una còpia"}},
{"Arrastra la cabecera de una actividad para moverla. Los nombres de los alumnos se comparten entre las tres evaluaciones.\nSin marcar, se aplica el peso a una nota sobre 10. Con «Ya ponderada», se usa la escala elegida debajo.",new[]{"Jarduera bat lekuz aldatzeko, arrastatu zutabearen goiburua. Hiru ebaluazioetan ikasle-zerrenda bera erabiltzen da.\nEhunekoa aplikatu baduzu, markatu «Haztatuta». Bestela, sartu nota 0tik 10era.","Per moure una activitat, arrossega la capçalera de la columna. La llista d’alumnes és la mateixa per a les tres avaluacions.\nMarca «Ja ponderada» si ja has aplicat el percentatge. Si no, introdueix la nota sobre 10."}},
{"Nota final = (1.ª evaluación + 2.ª evaluación + 3.ª evaluación) / 3.\nUna evaluación sin notas queda pendiente. Un cero escrito sí cuenta.",new[]{"Azken nota = (1. ebaluazioa + 2. ebaluazioa + 3. ebaluazioa) / 3.\nEbaluazioren bateko nota falta bada, ez da batezbestekoa kalkulatuko. Zeroa sartuz gero, kontuan hartuko da.","Nota final = (1a avaluació + 2a avaluació + 3a avaluació) / 3.\nSi falta la nota d’alguna avaluació, la mitjana queda pendent. Si hi introdueixes un zero, compta per a la mitjana."}},
{"Nota final",new[]{"Azken nota","Nota final"}},
{"Nota final / 10",new[]{"Azken nota / 10","Nota final / 10"}},
{"Participación",new[]{"Parte-hartzea","Participació"}},
{"Alumno",new[]{"Ikaslea","Alumne"}},
{"+ Alumno",new[]{"+ Ikaslea","+ Alumne"}},
{"Eliminar alumno",new[]{"Ezabatu ikaslea","Elimina l’alumne"}},
{"Abrir copia",new[]{"Ireki kopia","Obre una còpia"}},
{"Exportar a PDF",new[]{"Esportatu PDF gisa","Exporta en PDF"}},
{"Aceptar",new[]{"Ados","Accepta"}},
{"Cancelar",new[]{"Utzi","Cancel·la"}},
{"Grupo 1",new[]{"1. taldea","Grup 1"}},
{"Confirmar eliminación",new[]{"Berretsi ezabaketa","Confirma l’eliminació"}},
{"Grupo eliminado   ·   Grupo activo: ",new[]{"Taldea ezabatu da   ·   Uneko taldea: ","Grup eliminat   ·   Grup actiu: "}},
{"Revisar",new[]{"Egiaztatu","Revisa"}},
{" medias calculadas",new[]{" batezbesteko kalkulatuta"," mitjanes calculades"}},
{"Total / 10",new[]{"Guztira / 10","Total / 10"}},
{"Peso (%)",new[]{"Pisua (%)","Pes (%)"}},
{"Peso total   ",new[]{"Pisuen batura   ","Pes total   "}},
{"Documento PDF|*.pdf",new[]{"PDF dokumentua|*.pdf","Document PDF|*.pdf"}},
{"puntos.",new[]{"puntuak.","punts."}},
{"décimas.",new[]{"hamarrenak.","dècimes."}},
{"No se pudo guardar el idioma.",new[]{"Ezin izan da hizkuntza gorde.","No s’ha pogut desar l’idioma."}},
{"Idioma",new[]{"Hizkuntza","Idioma"}}
 };
 class DayCell:Control{
 public DateTime date{get;set;}
 public string note;
 public Color highlight;
 public DayCell(){DoubleBuffered=true;Cursor=Cursors.Hand;SetStyle(ControlStyles.StandardDoubleClick,true);}
 protected override void OnPaint(PaintEventArgs e){
 if(date==DateTime.MinValue)return;
 bool marked=!String.IsNullOrWhiteSpace(note);
 var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
 string num=date.Day.ToString();
 TextRenderer.DrawText(e.Graphics,num,Font,new Rectangle(9,0,Width-18,Math.Min(Height,28)),ForeColor,flags);
 if(!marked)return;
 e.Graphics.FillPolygon(Brushes.DarkOrange,new[]{new Point(Width-15,0),new Point(Width,0),new Point(Width,15)});
 if(Height>44)TextRenderer.DrawText(e.Graphics,note.Replace("\r"," ").Replace("\n"," "),Font,new Rectangle(9,24,Width-18,Height-26),highlight,TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
 }}
 Panel agenda=new Panel{Dock=DockStyle.Fill,Visible=false};
 DateTime month=DateTime.Today.AddDays(1-DateTime.Today.Day);
 DayCell[] days=new DayCell[42];
 Label[] weekdays=new Label[7];
 Button previousMonth,nextMonth,todayButton,pdfButton;
 Label monthTitle;
 ToolTip dayTip=new ToolTip();
 CultureInfo CalendarCulture(){return CultureInfo.GetCultureInfo(Loc("gl-ES","es-ES","eu-ES","ca-ES"));}
 void BuildAgenda(){
 var header=new Panel{Dock=DockStyle.Top,Height=44};
 previousMonth=new Button{Text="←",Width=50,Height=36};
 nextMonth=new Button{Text="→",Width=50,Height=36};
 todayButton=new Button{Width=104,Height=36,Tag=true};
 monthTitle=new Label{Width=288,Height=36,TextAlign=ContentAlignment.MiddleCenter,Font=new Font(Font.FontFamily,14,FontStyle.Bold)};
 header.Controls.AddRange(new Control[]{previousMonth,monthTitle,nextMonth,todayButton});
 Action position=()=>{monthTitle.Left=(header.Width-monthTitle.Width)/2;previousMonth.Left=monthTitle.Left-54;nextMonth.Left=monthTitle.Right+4;todayButton.Left=header.Width-104;};
 header.Resize+=(o,e)=>position();position();
 previousMonth.Click+=(o,e)=>{month=month.AddMonths(-1);RefreshAgenda();};
 nextMonth.Click+=(o,e)=>{month=month.AddMonths(1);RefreshAgenda();};
 todayButton.Click+=(o,e)=>{month=DateTime.Today.AddDays(1-DateTime.Today.Day);RefreshAgenda();};
 var table=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=7,ColumnCount=7};
 table.RowStyles.Add(new RowStyle(SizeType.Absolute,26));
 for(int i=0;i<7;i++){
 table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/7));
 if(i>0)table.RowStyles.Add(new RowStyle(SizeType.Percent,100f/6));
 weekdays[i]=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
 table.Controls.Add(weekdays[i],i,0);
 }
 for(int i=0;i<42;i++){
 var cell=new DayCell{Dock=DockStyle.Fill,Margin=new Padding(1)};
 days[i]=cell;table.Controls.Add(cell,i%7,1+i/7);
 cell.Click+=(o,e)=>{
 if(cell.date==DateTime.MinValue||sharedDays==null)return;
 var updated=EditObservation(cell.date.ToString("D",CalendarCulture()),cell.note);
 if(updated!=null&&updated!=cell.note)SaveDay(cell.date,updated);
 };
 }
 agenda.Controls.AddRange(new Control[]{table,header});
 Disposed+=(o,e)=>dayTip.Dispose();
 }
 const string AlarmFile="avisos.dat";
 Dictionary<string,string> alarmTimes=new Dictionary<string,string>();
 const string AgendaName="calendario.dat";
 Dictionary<string,string> sharedDays;
 History calendarHistory=new History();
 string AgendaStatus(){return Loc("Calendario xeral   ·   Gardado automático","Calendario general   ·   Guardado automático","Egutegi orokorra   ·   Gordetze automatikoa","Calendari general   ·   Desament automàtic");}
 Dictionary<string,string> MergeDays(IEnumerable<GroupData> list){
 var result=new Dictionary<string,string>();
 foreach(var d in list)if(d.calendar!=null)foreach(var pair in d.calendar){
 if(string.IsNullOrWhiteSpace(pair.Value))continue;
 string old;
 if(!result.TryGetValue(pair.Key,out old))result[pair.Key]=pair.Value;
 else if(old!=pair.Value)result[pair.Key]=old+Environment.NewLine+Environment.NewLine+pair.Value;
 }
 return result;
 }
 void WriteAgenda(string root,Dictionary<string,string> data){
 var bytes=System.Text.Encoding.UTF8.GetBytes(json.Serialize(data));
 var dest=Path.Combine(root,AgendaName);
 vault.Save(dest,bytes,true);
 }
 Dictionary<string,string> ReadAgenda(string path){
 var bytes=vault.Open(File.ReadAllBytes(path));
 var result=json.Deserialize<Dictionary<string,string>>(System.Text.Encoding.UTF8.GetString(bytes));
 if(result==null)throw new InvalidDataException();
 return result;
 }
 void InitAgenda(){
 if(sharedDays!=null)return;
 string file=Path.Combine(folder,AgendaName);
 try{
 if(File.Exists(Path.Combine(folder,AlarmFile)))alarmTimes=ReadAgenda(Path.Combine(folder,AlarmFile));
 if(File.Exists(file))sharedDays=ReadAgenda(file);
 else{
 var merged=MergeDays(groups.Items.Cast<GroupData>());
 if(merged.Count>0)WriteAgenda(folder,merged);
 sharedDays=merged;
 }
 foreach(GroupData d in groups.Items)d.calendar=null;
 }catch{sharedDays=null;Notice(Loc("Non se puido abrir o calendario.","No se pudo abrir el calendario.","Ezin izan da egutegia ireki.","No s’ha pogut obrir el calendari."));}
 }
 bool CommitDays(Dictionary<string,string> updated){
 try{WriteAgenda(folder,updated);}
 catch{Notice(Loc("Non se puido gardar a anotación.","No se pudo guardar la anotación.","Ezin izan da oharra gorde.","No s’ha pogut desar l’anotació."));return false;}
 sharedDays=updated;ModifiedCloud();RefreshAgenda();status.Text=AgendaStatus();return true;
 }
 void SaveDay(DateTime date,string value){
 if(sharedDays==null)return;
 string key=date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
 var updated=new Dictionary<string,string>(sharedDays);
 if(string.IsNullOrWhiteSpace(value))updated.Remove(key);else updated[key]=value;
 var step=new Change{month=month,data=json.Serialize(sharedDays)};
 if(!CommitDays(updated))return;
 calendarHistory.back.Add(step);
 if(calendarHistory.back.Count>10)calendarHistory.back.RemoveAt(0);
 calendarHistory.forward.Clear();Buttons();
 }
 void TravelDay(bool forward){
 var source=forward?calendarHistory.forward:calendarHistory.back;
 var dest=forward?calendarHistory.back:calendarHistory.forward;
 if(source.Count==0)return;
 var step=source.Last();
 var prior=new Change{month=step.month,data=json.Serialize(sharedDays)};
 if(!CommitDays(json.Deserialize<Dictionary<string,string>>(step.data)))return;
 month=step.month;RefreshAgenda();dest.Add(prior);source.RemoveAt(source.Count-1);Buttons();
 }
 void RefreshAgenda(){
 var culture=CalendarCulture();
 tip.Text=Loc("Fai clic nun día para engadir ou editar unha anotación. O triángulo laranxa indica que hai unha anotación.","Haz clic en un día para añadir o editar una anotación. El triángulo naranja indica que hay una anotación.","Egin klik egun batean oharra gehitzeko edo aldatzeko. Triangelu laranjak ohar bat dagoela adierazten du.","Fes clic en un dia per afegir o editar una anotació. El triangle taronja indica que hi ha una anotació.");
 previousMonth.AccessibleName=Loc("Mes anterior","Mes anterior","Aurreko hilabetea","Mes anterior");
 nextMonth.AccessibleName=Loc("Mes seguinte","Mes siguiente","Hurrengo hilabetea","Mes següent");
 todayButton.Text=Loc("Hoxe","Hoy","Gaur","Avui");
 monthTitle.Text=culture.TextInfo.ToTitleCase(culture.DateTimeFormat.GetMonthName(month.Month))+"  "+month.Year;
 previousMonth.Enabled=month.Year>1;nextMonth.Enabled=month.Year<9999||month.Month<12;
 for(int i=0;i<7;i++){
 weekdays[i].Text=culture.DateTimeFormat.GetDayName((DayOfWeek)((i+1)%7));
 weekdays[i].Margin=Padding.Empty;weekdays[i].BackColor=BackColor;weekdays[i].ForeColor=accent;
 }
 var grid=(TableLayoutPanel)days[0].Parent;
 grid.SuspendLayout();
 grid.BackColor=mode.SelectedIndex==2?Color.White:BackColor;
 int start=((int)month.DayOfWeek+6)%7;
 int totalDays=DateTime.DaysInMonth(month.Year,month.Month);
 int weeks=(start+totalDays+6)/7;
 for(int row=1;row<=6;row++){
 grid.RowStyles[row].SizeType=row<=weeks?SizeType.Percent:SizeType.Absolute;
 grid.RowStyles[row].Height=row<=weeks?100f/weeks:0;
 }
 for(int i=0;i<42;i++){
 var cell=days[i];int d=i-start+1;
 cell.Visible=i<weeks*7;bool valid=d>0&&d<=totalDays;
 cell.date=valid?month.AddDays(d-1):DateTime.MinValue;
 string note=null;
 if(valid&&sharedDays!=null)sharedDays.TryGetValue(cell.date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),out note);
 cell.note=note??"";dayTip.SetToolTip(cell,cell.note);
 cell.Margin=mode.SelectedIndex==2?new Padding(i%7==0?1:0,i<7?1:0,1,1):new Padding(1);cell.Cursor=valid?Cursors.Hand:Cursors.Default;
 bool today=cell.date==DateTime.Today;
 cell.BackColor=!valid?BackColor:today?green:cell.note.Length>0?mint:i%7>=5?band:surface;
 cell.ForeColor=today?Color.White:ink;cell.highlight=today?Color.White:accent;
 cell.Invalidate();
 }
 grid.ResumeLayout();
 }

 string T(string key){
 if(key=="Calendario")return Loc("Calendario","Calendario","Egutegia","Calendari");
 if(key=="Exportar cuaderno")return ExportTitle();if(key=="Importar cuaderno")return ImportTitle();
 if(key=="Restaurar copia")return RestoreTitle();
 if(key=="Guardar plantilla")return new[]{"Gardar modelo","Guardar plantilla","Gorde txantiloia","Desa la plantilla"}[language];
 if(key=="Cargar plantilla")return new[]{"Cargar modelo","Cargar plantilla","Kargatu txantiloia","Carrega la plantilla"}[language];
 string[] values;string value;
 if(language>=2&&other.TryGetValue(key,out values))return values[language-2];
 if(language==1&&key=="Quitar actividad")return "Eliminar actividad";return language==0&&translations.TryGetValue(key,out value)?value:key;
 }
  void PlaceWeight(){
 if(state.Parent==null)return;
 state.Location=new Point(state.Parent.ClientSize.Width-state.Width,scale.Top+(scale.Height-state.Height)/2);
 }
 void Localize(){
 language=order[lang.SelectedIndex];
 UpdateCaption();
 lang.AccessibleName=T("Idioma");
 labels[4]=T("Calendario");labels[3]=T("Nota final");summary.Columns[0].HeaderText=T("Alumno");summary.Columns[4].HeaderText=T("Nota final / 10");summary.Columns[5].HeaderText=GradeTitle();
 Text=T("Cuaderno de Notas de Iria");
 foreach(var pair in captions)pair.Key.Text=T(pair.Value);
 for(int i=0;i<3;i++){labels[i]=T((i+1)+".ª evaluación");tabs[i].Text=labels[i];summary.Columns[i+1].HeaderText=labels[i];}
 ThemeNames();
 scale.Text=T("Las notas ya ponderadas están en puntos (0,2 aporta 0,2). Sin marcar, se leen en décimas (2 aporta 0,2).");
 if(group!=null)Display();
 }
 Notes(bool test){
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Cuaderno de Notas de Iria";Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(244,247,251);ForeColor=ink;
 Size=new Size(1190,720);MinimumSize=new Size(1110,540);StartPosition=FormStartPosition.CenterScreen;Padding=new Padding(18);
 var top=new Panel{Dock=DockStyle.Top,Height=174};
 groups.SetBounds(0,6,131,34);groups.DropDownWidth=360;groups.DropDownStyle=ComboBoxStyle.DropDownList;groups.Font=new Font(Font.FontFamily,13,FontStyle.Bold);
 var actions=new FlowLayoutPanel();actions.SetBounds(137,0,723,46);
 Btn(actions,T("+ Nuevo grupo"),()=>NewGroup(null),true);Btn(actions,T("Eliminar grupo"),DeleteGroup).Tag="red";Btn(actions,T("Renombrar"),RenameGroup);
 saveTpl=Btn(actions,"Guardar plantilla",SaveTemplate,true);loadTpl=Btn(actions,"Cargar plantilla",LoadTemplate);
 undo=Btn(actions,T("← Deshacer"),()=>Travel(false));redo=Btn(actions,T("Rehacer →"),()=>Travel(true));
 groups.SelectionChangeCommitted+=(o,e)=>{var next=groups.SelectedItem as GroupData;if(next!=null&&next!=group){if(Flush())ActivateGroup(next);else groups.SelectedItem=group;}};
 var actionFont=new Font(Font.FontFamily,9);
 foreach(Button btn in actions.Controls){btn.Font=actionFont;btn.AutoSize=false;btn.Height=35;btn.TextChanged+=(o,e)=>btn.Width=TextRenderer.MeasureText(btn.Text,btn.Font).Width+20;btn.Width=TextRenderer.MeasureText(btn.Text,btn.Font).Width+20;btn.Padding=new Padding(0);btn.Margin=new Padding(0,3,3,3);}
 state.AutoSize=true;state.UseMnemonic=false;state.TextAlign=ContentAlignment.MiddleRight;state.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 top.Width=ClientSize.Width-36;
 tools.Dock=DockStyle.None;tools.SetBounds(0,50,top.Width-502,46);tools.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
 Btn(tools,T("+ Alumno"),()=>{g.Rows.Add();g.CurrentCell=g[0,g.RowCount-1];Changed();},true);
 Btn(tools,T("Eliminar alumno"),()=>{int i=g.CurrentCell==null?-1:g.CurrentCell.RowIndex;if(i<3||g.RowCount<=4){Notice(T("Selecciona un alumno. Debe quedar al menos uno."));return;}if(Ask(T("¿Eliminar este alumno y sus notas de las tres evaluaciones?")))RemoveStudent(i);});
 Btn(tools,T("+ Actividad"),()=>ResizeBook(1),true);
 Btn(tools,"Quitar actividad",DeleteActivity);
 var exportAll=Btn(tools,"Exportar cuaderno",ExportAll,true);
 var importAll=Btn(tools,"Importar cuaderno",ImportAll);
 top.Controls.AddRange(new Control[]{exportAll,importAll});
 foreach(var item in new[]{exportAll,importAll}){
 item.AutoSize=false;item.Padding=Padding.Empty;item.SetBounds(top.Width-(item==exportAll?494:344),56,144,29);
 item.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 }
 var restore=Btn(tools,"Restaurar copia",RestoreCopy);restore.Tag="red";
 top.Controls.Add(restore);restore.AutoSize=false;restore.SetBounds(top.Width-194,53,194,35);restore.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 foreach(Button btn in tools.Controls){btn.Padding=new Padding(2,1,2,1);btn.Margin=new Padding(0,3,5,3);}
 tip=new Label{AutoSize=true,Location=new Point(0,97)};
 scale.Location=new Point(0,141);scale.AutoSize=true;
 scale.Text=T("Las notas ya ponderadas están en puntos (0,2 aporta 0,2). Sin marcar, se leen en décimas (2 aporta 0,2).");
 scale.CheckedChanged+=(o,e)=>Changed();
 top.Controls.AddRange(new Control[]{groups,actions,state,tools,tip,scale});
 top.SizeChanged+=(o,e)=>PlaceWeight();
 scale.SizeChanged+=(o,e)=>PlaceWeight();
 state.SizeChanged+=(o,e)=>PlaceWeight();
 status.Dock=DockStyle.Bottom;status.Height=34;status.TextAlign=ContentAlignment.MiddleLeft;
 g.Dock=DockStyle.Fill;g.BackgroundColor=Color.White;g.BorderStyle=BorderStyle.None;g.GridColor=Color.FromArgb(212,224,233);
 g.AllowUserToAddRows=g.AllowUserToDeleteRows=g.AllowUserToResizeRows=false;g.RowHeadersVisible=false;g.RowHeadersWidth=64;g.RowHeadersWidthSizeMode=DataGridViewRowHeadersWidthSizeMode.DisableResizing;SetupDrag();g.RowTemplate.Height=34;
 g.EnableHeadersVisualStyles=false;g.ColumnHeadersDefaultCellStyle.BackColor=ink;g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.ColumnHeadersHeight=37;
 g.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;g.ColumnHeadersDefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
 g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(180,222,244);g.DefaultCellStyle.SelectionForeColor=ink;
 g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(246,249,252);
 var bottom=new Panel{Dock=DockStyle.Bottom,Height=47};
 var bar=new FlowLayoutPanel{Dock=DockStyle.Fill};
 var pdfBox=new FlowLayoutPanel{Dock=DockStyle.Right,Width=444};
 bottom.Controls.AddRange(new Control[]{bar,pdfBox});
 Btn(pdfBox,"Guardar copia",SaveCopy,true);Btn(pdfBox,"Abrir copia",OpenCopy);
 var export=Btn(pdfBox,T("Exportar a PDF"),ExportPdf,true);foreach(Button button in pdfBox.Controls){
 button.AutoSize=false;button.Padding=Padding.Empty;button.Size=new Size(button==export?154:139,40);button.Margin=new Padding(0,3,button==export?0:6,3);}
 for(int k=0;k<4;k++){int idx=k;tabs[k]=Btn(bar,labels[k],()=>Switch(idx));tabs[k].AutoSize=false;tabs[k].Size=new Size(144,40);}

 pdfButton=export;BuildAgenda();var calendar=tabs[4]=Btn(bar,"Calendario",()=>Switch(4));
 calendar.AutoSize=false;calendar.Height=40;bar.WrapContents=false;
 Action fitTabs=()=>{
 int width=Math.Min(144,Math.Max(1,bar.ClientSize.Width/5-7));
 foreach(Button item in bar.Controls){item.Padding=Padding.Empty;item.Width=width;}
 };
 bar.SizeChanged+=(o,e)=>fitTabs();fitTabs();
 summary.Dock=DockStyle.Fill;summary.ReadOnly=true;summary.AllowUserToResizeRows=false;summary.AllowUserToResizeColumns=false;summary.AllowUserToAddRows=summary.AllowUserToDeleteRows=summary.RowHeadersVisible=false;
 summary.BackgroundColor=Color.White;summary.BorderStyle=BorderStyle.None;summary.EnableHeadersVisualStyles=false;
 summary.ColumnHeadersDefaultCellStyle=g.ColumnHeadersDefaultCellStyle.Clone();summary.ColumnHeadersHeight=40;summary.RowTemplate.Height=36;
  summary.DefaultCellStyle=g.DefaultCellStyle.Clone();summary.AlternatingRowsDefaultCellStyle.BackColor=Color.AliceBlue;
 summary.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
 foreach(string caption in new[]{T("Alumno"),labels[0],labels[1],labels[2],T("Nota final / 10")})summary.Columns.Add("c"+summary.ColumnCount,caption);
 summary.Columns.Add("grade",GradeTitle());summary.Columns[5].FillWeight=115;summary.Columns[0].FillWeight=155;summary.Columns[0].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
 summary.Columns[4].DefaultCellStyle.BackColor=mint;summary.Columns[4].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
 var footer=new Panel{Dock=DockStyle.Bottom,Height=36};
 status.Dock=DockStyle.Fill;syncButton.Dock=DockStyle.Right;
 syncButton.Click+=(o,e)=>SyncPanel();
 updateButton.Click+=(o,e)=>CheckUpdates(true);
 footer.Controls.AddRange(new Control[]{status,updateButton,new Panel{Width=6,Dock=DockStyle.Right},syncButton});
 Controls.AddRange(new Control[]{g,summary,agenda,bottom,footer,top});
 mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.FlatStyle=FlatStyle.Flat;mode.SetBounds(top.Width-194,9,90,32);mode.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 lang.DropDownStyle=ComboBoxStyle.DropDownList;lang.FlatStyle=FlatStyle.Flat;lang.Items.AddRange(new object[]{"Galego","Euskara","Català","Español"});
 lang.AccessibleName=T("Idioma");lang.SetBounds(top.Width-98,9,98,32);lang.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 foreach(var picker in new[]{mode,lang}){
 picker.DrawMode=DrawMode.OwnerDrawFixed;picker.ItemHeight=22;
 picker.DrawItem+=(sender,e)=>{
 if(e.Index<0)return;
 bool active=(e.State&DrawItemState.Selected)!=0;
 using(var brush=new SolidBrush(active?green:picker.BackColor))e.Graphics.FillRectangle(brush,e.Bounds);
 TextRenderer.DrawText(e.Graphics,picker.Items[e.Index].ToString(),picker.Font,e.Bounds,active?Color.White:picker.ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
 };
 }
 top.Controls.Add(lang);lang.BringToFront();
 top.Controls.Add(mode);mode.BringToFront();groups.FlatStyle=FlatStyle.Flat;groups.DrawMode=DrawMode.OwnerDrawFixed;groups.ItemHeight=28;
 groups.DrawItem+=(sender,e)=>{
 if(e.Index<0)return;
 bool hot=(e.State & DrawItemState.Selected)!=0;
 using(var brush=new SolidBrush(hot?green:groups.BackColor))e.Graphics.FillRectangle(brush,e.Bounds);
 TextRenderer.DrawText(e.Graphics,groups.Items[e.Index].ToString(),groups.Font,e.Bounds,hot?Color.White:groups.ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 };
 g.CurrentCellDirtyStateChanged+=(o,e)=>{if(g.IsCurrentCellDirty&&g.CurrentCell is DataGridViewCheckBoxCell)g.CommitEdit(DataGridViewDataErrorContexts.Commit);};
 g.CellValueChanged+=(o,e)=>Changed();title.TextChanged+=(o,e)=>Changed();
 NoteEvents(g);NoteEvents(summary);Shown+=(o,e)=>{ResumeView();if(!test){StartSync();CheckUpdates();LocalizeDesktopFile();}};
 FormClosing+=(o,e)=>{g.EndEdit();if(dirty&&!Auto()&&!Ask(T("No se pudo guardar. ¿Salir sin guardar?")))e.Cancel=true;if(!e.Cancel&&WaitForSync()){e.Cancel=true;return;}if(!e.Cancel)try{Remember();}catch{};};
 folder=test?Path.GetFullPath("work/test-"+Guid.NewGuid()):Path.Combine(Path.GetDirectoryName(path),"Grupos");
 if(!test){
 try{PreparePrivateFolder();}catch{MessageBox.Show("No se pudo preparar la carpeta protegida. Los originales se conservan.",Text);return;}
 }
 Directory.CreateDirectory(folder);
 Rollback();
 string languageFile=Path.Combine(folder,"idioma.txt");
 int selectedLanguage=0;
 try{if(File.Exists(languageFile))selectedLanguage=Math.Max(0,Array.IndexOf(codes,File.ReadAllText(languageFile).Trim()));}catch{}
 lang.SelectedIndex=Array.IndexOf(order,selectedLanguage);Localize();
 lang.SelectedIndexChanged+=(o,e)=>{
 if(lang.SelectedIndex<0||order[lang.SelectedIndex]==language)return;
 if(!Flush()){lang.SelectedIndex=Array.IndexOf(order,language);return;}
 Localize();
 try{File.WriteAllText(languageFile,codes[language]);ModifiedCloud();if(!test)LocalizeDesktopFile();}catch{status.Text=language==0?"Non se puido gardar o idioma.":T("No se pudo guardar el idioma.");}
 };
 string pref=Path.Combine(folder,"tema.txt");
 try{if(File.Exists(pref))mode.SelectedIndex=Math.Max(0,Array.IndexOf(themeCodes,File.ReadAllText(pref).Trim()));}catch{}
 Theme();
 mode.SelectedIndexChanged+=(o,e)=>{if(translatingTheme||mode.SelectedIndex<0)return;
 g.EndEdit();Theme();
 try{File.WriteAllText(pref,themeCodes[mode.SelectedIndex]);ModifiedCloud();}catch{status.Text=T("No se pudo guardar la preferencia de color.");}
 };
 if(test){path=Path.Combine(folder,"actual.json");return;}
 try{StartVault();}catch{Notice(L("Non se puido abrir o caderno. Comproba que non estea aberto e que teñas acceso aos ficheiros.","No se pudo abrir el cuaderno. Comprueba que no esté abierto y que tengas acceso a los archivos.","Ezin izan da koadernoa ireki. Egiaztatu itxita dagoela eta fitxategiak erabil ditzakezula.","No s’ha pogut obrir el quadern. Comprova que estigui tancat i que tinguis accés als fitxers."));}
 }
 Moucho vault;
 bool ready;
 FileStream instance;
 string L(string gl,string es,string eu,string ca){return new[]{gl,es,eu,ca}[language];}
 string recoveryPath{get{return Path.Combine(folder,"recuperacion-dni.key");}}
 string RecoveryTitle(){return L("Recuperar contrasinal","Recuperar contraseña","Berreskuratu pasahitza","Recupera la contrasenya");}
 string newDni;
 static string Clean(string x){return x.ToUpperInvariant().Replace(" ","").Replace("-","").Replace(".","").Trim();}
 static bool ValidId(string raw){
 string n=Clean(raw);int value;
 return n.Length==9&&n.Take(8).All(c=>c>='0'&&c<='9')&&int.TryParse(n.Substring(0,8),out value)&&"TRWAGMYFPDXBNJZSQVHLCKE"[value%23]==n[8];
 }
 string BadId(){return L("Introduce un DNI válido coa letra.","Introduce un DNI válido con la letra.","Idatzi baliozko NAN bat letrarekin.","Introdueix un DNI vàlid amb la lletra.");}
 string IdLabel(){return language==2?"NAN":"DNI";}

 void ProtectPassword(string pass,string id){
 if(!ValidId(id))throw new InvalidDataException();
 byte[] clear=System.Text.Encoding.UTF8.GetBytes(pass);
 try{using(var wrap=new Moucho("IriaRecovery2|"+Clean(id),null)){
 var data=System.Security.Cryptography.ProtectedData.Protect(wrap.Seal(clear),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
 AtomicBytes(recoveryPath,data);
 }}finally{Array.Clear(clear,0,clear.Length);}
 }
 string Unwrap(string id){
 if(!ValidId(id))throw new InvalidDataException();
 var encrypted=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(recoveryPath),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
 using(var wrap=new Moucho("IriaRecovery2|"+Clean(id),encrypted)){
 byte[] clear=wrap.Open(encrypted);
 try{
 string pw=System.Text.Encoding.UTF8.GetString(clear);
 var marker=File.ReadAllBytes(Path.Combine(folder,"acceso.key"));
 using(var proof=new Moucho(pw,marker))if(!proof.Open(marker).SequenceEqual(System.Text.Encoding.ASCII.GetBytes("MOUCHO-ACCESS-01")))throw new InvalidDataException();
 return pw;
 }finally{Array.Clear(clear,0,clear.Length);}
 }}

 string RecoveryForm(){
 using(var f=new Form{Text=RecoveryTitle(),Icon=Icon,Font=Font,BackColor=BackColor,ForeColor=ink,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(525,254),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 var hint=new Label{Left=22,Top=18,Width=480,Height=55,Text=L("Introduce o DNI e escolle Windows Hello ou o contrasinal da túa conta de Windows.","Introduce el DNI y elige Windows Hello o la contraseña de tu cuenta de Windows.","Idatzi NANa eta aukeratu Windows Hello edo Windows kontuko pasahitza.","Introdueix el DNI i tria Windows Hello o la contrasenya del teu compte de Windows.")};
 var caption=new Label{Left=22,Top=76,Width=475,Text=IdLabel()};
 var field=new TextBox{Left=22,Top=101,Width=481,TabIndex=0,BackColor=surface,ForeColor=ink,MaxLength=20};
 var saved=new CheckBox{Top=140,Left=22,Width=480,Visible=false,TabIndex=1};
 var error=new Label{Left=22,Top=137,Width=480,Height=52,ForeColor=warning};
 var cancel=new Button{Left=381,Top=195,Width=122,Height=40,Text=T("Cancelar"),DialogResult=DialogResult.Cancel,TabIndex=3};
 var ok=new Button{Left=22,Top=195,Width=147,Height=40,Text="Windows Hello",Tag=true,TabIndex=1};
 var windows=new Button{Left=176,Top=195,Width=198,Height=40,Text=L("Contrasinal de Windows","Contraseña de Windows","Windows pasahitza","Contrasenya de Windows"),TabIndex=2};
 string recovered=null;
 bool checking=false;
 EventHandler verify=async (o,e)=>{
 if(checking)return;
 if(recovered!=null){f.DialogResult=DialogResult.OK;return;}
 if(!ValidId(field.Text)){error.Text=BadId();return;}
 string id=field.Text;
 checking=true;ok.Enabled=windows.Enabled=false;field.ReadOnly=true;error.Text="";
 bool passwordMode=o==windows;string reason="UI";
 int verified=-1;
 try{
  if(passwordMode){
   var prompt=L("Usa o contrasinal da conta de Windows actual.","Usa la contraseña de la cuenta de Windows actual.","Erabili uneko Windows kontuaren pasahitza.","Fes servir la contrasenya del compte de Windows actual.");
   verified=WindowsPassword.Verify(f.Handle,T("Cuaderno de Notas de Iria"),prompt,out reason)?1:0;
  }else verified=await Hello.Verify(f.Handle,T("Cuaderno de Notas de Iria")+" · "+RecoveryTitle());
 }catch(Exception){verified=-1;}
 if(f.IsDisposed||!f.Visible)return;
 checking=false;ok.Enabled=windows.Enabled=true;field.ReadOnly=false;
 if(verified!=1){
  if(passwordMode){
   switch(reason){
    case "cancel":error.Text="";break;
    case "SID":error.Text=L("Usa a mesma conta coa que iniciaches Windows.","Usa la misma cuenta con la que iniciaste Windows.","Erabili Windowsen saioa hasteko erabili duzun kontua.","Fes servir el mateix compte amb què has iniciat Windows.");break;
    case "empty":error.Text=L("Precisas un contrasinal de Windows ou Windows Hello.","Necesitas una contraseña de Windows o Windows Hello.","Windows pasahitza edo Windows Hello behar duzu.","Cal una contrasenya de Windows o Windows Hello.");break;
    case "CredUI 775":error.Text=L("Windows non puido procesar a identificación (775). Escolle Contrasinal nas opcións de inicio.","Windows no pudo procesar la identificación (775). Elige Contraseña en las opciones de inicio.","Windowsek ezin izan du identifikazioa prozesatu (775). Aukeratu Pasahitza.","Windows no ha pogut processar la identificació (775). Tria Contrasenya.");break;
    case "Windows 1326":error.Text=L("Windows rexeitou as credenciais (1326). Usa o contrasinal, non o PIN.","Windows rechazó las credenciales (1326). Usa la contraseña, no el PIN.","Windowsek kredentzialak baztertu ditu (1326). Erabili pasahitza, ez PINa.","Windows ha rebutjat les credencials (1326). Fes servir la contrasenya, no el PIN.");break;
    case "Windows 1909":error.Text=L("Conta bloqueada (1909). Non volvas tentalo agora.","Cuenta bloqueada (1909). No vuelvas a intentarlo ahora.","Kontua blokeatuta (1909). Ez saiatu berriro orain.","Compte bloquejat (1909). No ho tornis a provar ara.");break;
    default:error.Text=L("Non se puido completar a verificación.","No se pudo completar la verificación.","Ezin izan da egiaztapena osatu.","No s’ha pogut completar la verificació.")+" ("+reason+")";break;
   }
  }
  else if(verified<0){error.Text=L("Windows Hello non está dispoñible. Preme «Contrasinal de Windows».","Windows Hello no está disponible. Pulsa «Contraseña de Windows».","Windows Hello ez dago erabilgarri. Sakatu «Windows pasahitza».","Windows Hello no està disponible. Prem «Contrasenya de Windows».");windows.Focus();}
  else error.Text=L("Non se confirmou a identidade. Téntao de novo.","No se confirmó la identidad. Vuelve a intentarlo.","Ezin izan da identitatea egiaztatu. Saiatu berriro.","No s’ha confirmat la identitat. Torna-ho a provar.");
  return;
 }
 try{recovered=Unwrap(id);}
 catch{error.Text=L("Comproba o DNI e a conta de Windows.","Comprueba el DNI y la cuenta de Windows.","Egiaztatu NANa eta Windows kontua.","Comprova el DNI i el compte de Windows.");return;}
 windows.Visible=false;ok.Text=T("Aceptar");field.ReadOnly=true;field.UseSystemPasswordChar=true;field.Text=recovered;error.Visible=false;
 caption.Text=L("Contrasinal","Contraseña","Pasahitza","Contrasenya");
 hint.Text=L("Acceso recuperado. Podes ver o contrasinal antes de continuar.","Acceso recuperado. Puedes ver tu contraseña antes de continuar.","Sarbidea berreskuratu duzu. Jarraitu aurretik pasahitza ikus dezakezu.","Has recuperat l’accés. Pots veure la contrasenya abans de continuar.");
 saved.Text=L("Amosar contrasinal","Mostrar contraseña","Erakutsi pasahitza","Mostra la contrasenya");
 saved.Visible=true;saved.CheckedChanged+=(x,y)=>{ok.Enabled=true;field.UseSystemPasswordChar=!saved.Checked;};
 };
 ok.Click+=verify;windows.Click+=verify;
 f.Controls.AddRange(new Control[]{hint,caption,field,saved,error,ok,cancel,windows});f.CancelButton=cancel;f.AcceptButton=ok;StyleButtons(f);TitleColor(f);
 if(f.ShowDialog()!=DialogResult.OK)return null;
 return recovered;
 }}

 string Password(bool create,bool foreign){
 using(var f=new Form{Text=Text,Icon=Icon,Font=Font,BackColor=BackColor,ForeColor=ink,StartPosition=Visible?FormStartPosition.CenterParent:FormStartPosition.CenterScreen,ClientSize=new Size(508,create?462:foreign?270:323),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 var heading=new Label{Left=22,Top=18,Width=466,Height=41,Font=new Font(Font.FontFamily,15,FontStyle.Bold),ForeColor=accent,
 Text=create?L("Crea o teu contrasinal","Crea tu contraseña","Sortu pasahitza","Crea la contrasenya"):foreign?L("Contrasinal da copia","Contraseña de la copia","Kopiaren pasahitza","Contrasenya de la còpia"):L("Abre o caderno","Abre el cuaderno","Ireki koadernoa","Obre el quadern")};
 var hint=new Label{Left=23,Top=64,Width=462,Height=create?83:50,Text=create?
 L("Usa polo menos 12 caracteres. Para recuperar o contrasinal nesta conta precisas o DNI e Windows Hello ou o contrasinal de Windows.",
 "Usa al menos 12 caracteres. Para recuperar la contraseña en esta cuenta necesitas tu DNI y Windows Hello o la contraseña de Windows.",
 "Erabili gutxienez 12 karaktere. Kontu honetan pasahitza berreskuratzeko NANa eta Windows Hello edo Windows pasahitza behar dituzu.",
 "Fes servir almenys 12 caràcters. Per recuperar la contrasenya en aquest compte calen el DNI i Windows Hello o la contrasenya de Windows."):
 foreign?L("Introduce o contrasinal co que se gardou a copia.","Introduce la contraseña con la que se guardó la copia.","Sartu kopia gordetzeko erabilitako pasahitza.","Introdueix la contrasenya amb què es va desar la còpia."):
 L("Introduce o contrasinal para acceder ás notas.","Introduce tu contraseña para acceder a las notas.","Sartu pasahitza notak ikusteko.","Introdueix la contrasenya per accedir a les notes.")};
 int y=create?150:111;
 var label=new Label{Left=24,Top=y,Width=455,Height=23,Text=L("Contrasinal","Contraseña","Pasahitza","Contrasenya")};
 var first=new TextBox{Left=24,Top=y+24,Width=460,MaxLength=512,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink,TabIndex=0,AccessibleName=label.Text};
 var again=new Label{Left=24,Top=y+72,Width=455,Height=23,Visible=create,Text=L("Repite o contrasinal","Repite la contraseña","Idatzi berriro pasahitza","Repeteix la contrasenya")};
 var second=new TextBox{Left=24,Top=y+96,Width=460,Visible=create,MaxLength=512,UseSystemPasswordChar=true,BackColor=surface,ForeColor=ink,TabIndex=1,AccessibleName=again.Text};
var dni=new TextBox{Left=24,Top=312,Width=460,MaxLength=20,Visible=create,TabIndex=2,BackColor=surface,ForeColor=ink};
 var idname=new Label{Left=24,Top=287,Width=450,Text=IdLabel(),Visible=create};
 var recover=new Button{Left=24,Top=172,Width=460,Height=36,Text=RecoveryTitle(),Visible=!create&&!foreign,TabIndex=5};
 string recovered=null;
 recover.Click+=(o,e)=>{
 if(!File.Exists(recoveryPath)){Notice(L("Esta conta non ten recuperación por DNI.","Esta cuenta no tiene recuperación por DNI.","Kontu honetan ezin da pasahitza NANarekin berreskuratu.","Aquest compte no té activada la recuperació amb DNI."));return;}
 recovered=RecoveryForm();if(recovered!=null)f.DialogResult=DialogResult.OK;
 };
 f.Controls.AddRange(new Control[]{dni,idname,recover});
 int bottom=f.ClientSize.Height-61;
 var msg=new Label{Left=24,Top=bottom-42,Width=456,Height=41,ForeColor=warning};
 var cancel=new Button{Text=T("Cancelar"),Left=193,Top=bottom,Width=130,Height=39,DialogResult=DialogResult.Cancel,TabIndex=3};
 var ok=new Button{Text=create?L("Crear","Crear","Sortu","Crea"):L("Abrir","Abrir","Ireki","Obre"),Tag=true,Left=334,Top=bottom,Width=150,Height=39,TabIndex=2};
 ok.Click+=(o,e)=>{
 if(String.IsNullOrWhiteSpace(first.Text)||(create&&first.Text.Normalize().Length<12)){msg.Text=create?L("Usa polo menos 12 caracteres.","Usa al menos 12 caracteres.","Erabili gutxienez 12 karaktere.","Fes servir almenys 12 caràcters."):label.Text;first.Focus();return;}
 if(create&&first.Text.Normalize()!=second.Text.Normalize()){msg.Text=L("Os contrasinais non coinciden.","Las contraseñas no coinciden.","Pasahitzak ez datoz bat.","Les contrasenyes no coincideixen.");second.SelectAll();second.Focus();return;}
 if(create){if(!ValidId(dni.Text)){msg.Text=BadId();dni.Focus();return;}newDni=Clean(dni.Text);}
 f.DialogResult=DialogResult.OK;};
 f.Controls.AddRange(new Control[]{heading,hint,label,first,again,second,msg,cancel,ok});
 f.AcceptButton=ok;f.CancelButton=cancel;f.ActiveControl=first;StyleButtons(f);TitleColor(f);
 var result=Visible?f.ShowDialog(this):f.ShowDialog();
 string pass=result==DialogResult.OK?(recovered??first.Text):null;first.Clear();second.Clear();return pass;
 }}
 string Wrong(){return L("O contrasinal non é correcto ou o ficheiro está danado.","La contraseña es incorrecta o el archivo está dañado.","Pasahitza ez da zuzena edo fitxategia hondatuta dago.","La contrasenya és incorrecta o el fitxer està malmès.");}
 bool Unlock(){
 string marker=Path.Combine(folder,"acceso.key");
 var files=Directory.GetFiles(folder,"*.moucho");
 bool exists=File.Exists(marker);
 byte[] sample=exists?File.ReadAllBytes(marker):files.Length>0?File.ReadAllBytes(files[0]):null;
 var token=System.Text.Encoding.ASCII.GetBytes("MOUCHO-ACCESS-01");
 while(true){
 string password=Password(sample==null,false);if(password==null)return false;
 var candidate=new Moucho(password,sample);
 try{
 if(sample!=null){
 var opened=candidate.Open(sample);
 if(exists&&!opened.SequenceEqual(token))throw new System.Security.Cryptography.CryptographicException();
 Array.Clear(opened,0,opened.Length);
 }
 }catch(System.Security.Cryptography.CryptographicException){candidate.Dispose();Notice(Wrong());continue;}
 if(!exists){
 if(sample==null)ProtectPassword(password,newDni);
 candidate.Save(marker,token,false);
 var saved=File.ReadAllBytes(marker);
 using(var check=new Moucho(password,saved))if(!check.Open(saved).SequenceEqual(token))throw new InvalidDataException();
 }
 vault=candidate;return true;
 }}
 string Decode(byte[] bytes){return new System.Text.UTF8Encoding(false,true).GetString(bytes).TrimStart('\uFEFF');}
 GroupData OpenEncrypted(string file,bool external){
 var bytes=File.ReadAllBytes(file);
 if(vault.Matches(bytes))return ParseGroup(Decode(vault.Open(bytes)));
 if(!external)throw new InvalidDataException();
 while(true){
 string pw=Password(false,true);if(pw==null)return null;
 try{using(var key=new Moucho(pw,bytes))return ParseGroup(Decode(key.Open(bytes)));}
 catch(System.Security.Cryptography.CryptographicException){Notice(Wrong());}
 }}
 void PreparePrivateFolder(){
 string root=Path.GetDirectoryName(path);
 string old=Path.Combine(root,"Grupos");
 folder=Path.Combine(root,"Protegido");
 if(Directory.Exists(folder))return;
 string staging=Path.Combine(root,"Protegido-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(staging);
 if(Directory.Exists(old)){
 foreach(string file in Directory.GetFiles(old)){
 string name=Path.GetFileName(file);
 if(name!="acceso.key"&&name!="tema.txt"&&name!="idioma.txt"&&!name.EndsWith(".moucho",StringComparison.OrdinalIgnoreCase))continue;
 string dest=Path.Combine(staging,name);
 File.Copy(file,dest,false);
 if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(dest)))throw new IOException();
 }}
 Directory.Move(staging,folder);
 }
 void StartVault(){
 instance=new FileStream(Path.Combine(folder,"sesion.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
 if(!Unlock())return;
 var files=Directory.GetFiles(folder,"*.moucho");
 foreach(string file in files)try{
 var item=OpenEncrypted(file,false);item.file=file;
 if(String.IsNullOrWhiteSpace(item.name))item.name=L("Avaliación anterior","Evaluación anterior","Aurreko ebaluazioa","Avaluació anterior");
 groups.Items.Add(item);
 }catch{Notice(T("No se pudo leer el grupo ")+Path.GetFileName(file));}
 if(groups.Items.Count==0){
 if(files.Length>0)return;
 AddGroup(Make(Fresh()),T("Grupo 1"));
 }else ActivateGroup((GroupData)groups.Items[0]);
 ready=true;
 }
 protected override void Dispose(bool disposing){
 try{base.Dispose(disposing);}finally{if(disposing){if(vault!=null)vault.Dispose();if(instance!=null)instance.Dispose();}}
 }
 GroupData Make(Book d){
 var data=new GroupData{terms=new[]{d,Fresh(),Fresh()}};
 for(int k=1;k<3;k++){
 var b=data.terms[k];b.title=labels[k];b.cols=d.cols.ToArray();b.weights=d.weights.ToArray();b.directTen=d.directTen;
 b.included=d.included==null?new bool[d.cols.Length]:d.included.ToArray();
 b.rows=d.rows.Select(r=>new[]{r[0]}.Concat(Enumerable.Repeat("",d.cols.Length)).ToArray()).ToArray();
 }
 return data;
 }
 GroupData ParseGroup(string contents){
 var data=json.Deserialize<GroupData>(contents);
 if(data.terms==null)return Make(ReadLegacy(contents));
 if(data.terms.Length!=3||data.terms.Any(b=>b.rows.Length==0||b.rows.Length!=data.terms[0].rows.Length||b.cols.Length==0||b.weights.Length!=b.cols.Length||b.included!=null&&b.included.Length!=b.cols.Length||b.rows.Any(r=>r.Length!=b.cols.Length+1)))throw new InvalidDataException();
 return data;
 }
 bool Flush(){return g.EndEdit()&&(!dirty||Auto());}
 string Prompt(string caption,string value){
 using(var f=new Form{Text=caption,ClientSize=new Size(390,115),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,Font=Font,MinimizeBox=false,MaximizeBox=false}){
 var input=new TextBox{Text=value,Left=15,Top=15,Width=360,MaxLength=70};
 var ok=new Button{Text=T("Aceptar"),DialogResult=DialogResult.OK,Left=155,Top=60,Width=105,Height=34};
 var cancel=new Button{Text=T("Cancelar"),DialogResult=DialogResult.Cancel,Left=270,Top=60,Width=105,Height=34};
 f.Controls.AddRange(new Control[]{input,ok,cancel});f.BackColor=BackColor;f.ForeColor=ink;input.BackColor=surface;input.ForeColor=ink;ok.Tag=true;StyleButtons(f);TitleColor(f);f.AcceptButton=ok;f.CancelButton=cancel;
 while(f.ShowDialog(this)==DialogResult.OK){string name=input.Text.Trim();
 if(name.Length>0&&!groups.Items.Cast<GroupData>().Any(x=>String.Equals(x.name,name,StringComparison.OrdinalIgnoreCase)))return name;
 Notice(T("Escribe un nombre de grupo nuevo."));f.DialogResult=DialogResult.None;}
 return null;}
 }
 void DeleteGroup(){
 if(!Flush())return;
 var selected=group;
 string warningText=T("¿Quieres eliminar el grupo «")+selected.name+T("» y las notas de sus tres evaluaciones?\n\nEsta acción no se puede deshacer. Las copias exportadas se conservarán.");
 warningText+="\n\n"+Loc("As copias automáticas conservaranse.","Se conservarán las copias automáticas.","Kopia automatikoak gordeko dira.","Es conservaran les còpies automàtiques.");
 if(!Ask(warningText,T("Eliminar grupo")))return;
 using(var f=new Form{Text=T("Confirmar eliminación"),ClientSize=new Size(490,206),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,Font=Font,MinimizeBox=false,MaximizeBox=false,BackColor=BackColor,ForeColor=ink}){
 var label=new Label{Text=T("Para eliminar el grupo, escribe su nombre exacto"),Left=18,Top=15,Width=455,Height=24};
 var name=new Label{Text=selected.name,UseMnemonic=false,Left=18,Top=43,Width=455,Height=49,Font=new Font(Font,FontStyle.Bold)};
 var input=new TextBox{Left=18,Top=99,Width=454,BackColor=surface,ForeColor=ink};
 var ok=new Button{Text=T("Eliminar grupo"),DialogResult=DialogResult.OK,Left=302,Top=149,Width=170,Height=38,Enabled=false};
 var cancel=new Button{Text=T("Cancelar"),DialogResult=DialogResult.Cancel,Left=170,Top=149,Width=120,Height=38};
 input.TextChanged+=(o,e)=>{ok.Enabled=input.Text==selected.name;ok.BackColor=ok.Enabled?Color.Firebrick:surface;ok.ForeColor=ok.Enabled?Color.White:ink;};
 f.Controls.AddRange(new Control[]{input,label,name,cancel,ok});StyleButtons(f);TitleColor(f);f.CancelButton=cancel;
 ok.FlatAppearance.MouseOverBackColor=Color.DarkRed;
 ok.Paint+=(sender,e)=>{
 if(ok.Enabled)return;
 var inside=Rectangle.Inflate(ok.ClientRectangle,-1,-1);
 using(var fill=new SolidBrush(surface))e.Graphics.FillRectangle(fill,inside);
 var muted=mode.SelectedIndex==0?Color.FromArgb(90,99,110):Color.FromArgb(172,182,194);
 TextRenderer.DrawText(e.Graphics,ok.Text,ok.Font,inside,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
 };
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 try{RemoveConfirmed(selected,input.Text);}catch(Exception ex){Notice(T("No se pudo completar la eliminación. ")+ex.Message);}
 }
 }
 void RemoveConfirmed(GroupData selected,string typed){
 if(selected!=group||typed!=selected.name||String.IsNullOrEmpty(typed))return;
 string file=Path.GetFullPath(selected.file);
 if(!String.Equals(Path.GetDirectoryName(file),Path.GetFullPath(folder),StringComparison.OrdinalIgnoreCase)||Path.GetExtension(file)!=".moucho")throw new InvalidDataException();
 if(groups.Items.Count==1){
 AddGroup(Make(Fresh()),selected.name==T("Grupo 1")?T("Grupo nuevo"):T("Grupo 1"));
 if(dirty){Notice(T("No se pudo guardar un grupo vacío. El grupo original se conserva."));return;}
 }
 var next=groups.Items.Cast<GroupData>().First(x=>x!=selected);
 File.Delete(file);ModifiedCloud();
 histories.Remove(selected);groups.Items.Remove(selected);ActivateGroup(next);
 status.Text=T("Grupo eliminado   ·   Grupo activo: ")+next.name;
 }
 void RenameGroup(){if(!Flush())return;string name=Prompt(T("Renombrar grupo"),group.name);if(name==null)return;group.name=name;groups.Items[groups.SelectedIndex]=group;groups.SelectedItem=group;try{SaveLocal();}catch{dirty=true;status.Text=T("No se pudo guardar el nombre.");}}
 void NewGroup(GroupData imported){
 if(!Flush())return;
 string name=Prompt(T("Nombre del grupo"),imported==null?"":imported.name??"");
 if(name!=null)AddGroup(imported??Make(Fresh()),name);
 }
 void AddGroup(GroupData d,string name){
 d.name=name;d.file=Path.Combine(folder,Guid.NewGuid()+".moucho");groups.Items.Add(d);ActivateGroup(d);Auto();history.back.Clear();Buttons();
 }
 Button undo,redo,saveTpl,loadTpl;
 class Change {public DateTime month;public string data;public int tab,row,col;}
 class History {
 public string current;
 public List<Change> back=new List<Change>(),forward=new List<Change>();
 }
 Dictionary<GroupData,History> histories=new Dictionary<GroupData,History>();
 History history;
 void ActivateGroup(GroupData d){
 InitAgenda();
 group=d;groups.SelectedItem=d;if(term!=4)term=0;Display();
 if(!histories.TryGetValue(d,out history)){
 history=new History{current=json.Serialize(d)};histories.Add(d,history);
 }
 Buttons();
 }
 void Buttons(){
 var active=term==4?calendarHistory:history;if(active==null)return;undo.Enabled=active.back.Count>0;redo.Enabled=active.forward.Count>0;
 }
 void Record(){
 string now=json.Serialize(group);
 if(now==history.current)return;
 history.back.Add(new Change{month=month,data=history.current,tab=term,row=g.CurrentCell==null?3:g.CurrentCell.RowIndex,col=g.CurrentCell==null?0:g.CurrentCell.ColumnIndex});
 if(history.back.Count>10)history.back.RemoveAt(0);
 history.forward.Clear();history.current=now;Buttons();
 }
 void Travel(bool forward){
 if(term==4){TravelDay(forward);return;}
 if(history==null||!Flush())return;
 var source=forward?history.forward:history.back;
 var dest=forward?history.back:history.forward;
 if(source.Count==0)return;
 var step=source[source.Count-1];
 var prior=json.Deserialize<GroupData>(step.data);
 dest.Add(new Change{month=step.month,data=history.current,tab=step.tab,row=step.row,col=step.col});
 source.RemoveAt(source.Count-1);
 group.terms=prior.terms;group.calendar=prior.calendar;if(step.tab==4)month=step.month;history.current=step.data;term=step.tab;
 Display();Buttons();
 if(term<3){g.CurrentCell=g[Math.Min(step.col,g.ColumnCount-1),Math.Min(step.row,g.RowCount-1)];g.Focus();}
 dirty=true;
 try{SaveLocal();dirty=false;status.Text=group.name+"   ·   "+labels[term]+"   ·   "+(forward?T("Cambio rehecho"):T("Cambio deshecho"))+T(" y guardado");}
 catch{status.Text=T("No se pudo guardar el cambio. Usa Guardar copia.");}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
 if(key==(Keys.Control|Keys.Z)||key==(Keys.Control|Keys.Y)||key==(Keys.Control|Keys.Shift|Keys.Z)){
 Travel(key!=(Keys.Control|Keys.Z));return true;
 }
 return base.ProcessCmdKey(ref msg,key);
 }
 void Switch(int index){if(!Flush())return;term=index;Display();}
 void Display(){
 groups.Visible=tools.Visible=term!=4;undo.Parent.Left=term==4?0:137;
 foreach(Control item in undo.Parent.Controls)item.Visible=term!=4||item==undo||item==redo;
 Buttons();
 for(int i=0;i<5;i++){tabs[i].Tag=i==term;tabs[i].BackColor=i==term?green:surface;tabs[i].ForeColor=i==term?Color.White:ink;}
 bool final=term>=3;g.Visible=!final;summary.Visible=term==3;scale.Visible=!final;agenda.Visible=term==4;state.Visible=term!=4;pdfButton.Enabled=term!=4;
 saveTpl.Enabled=loadTpl.Enabled=!final;for(int i=0;i<4;i++)tools.Controls[i].Enabled=!final;StyleButtons(this);
 if(term==4){RefreshAgenda();status.Text=sharedDays==null?T("Error"):AgendaStatus();return;}
 if(!final){
 tip.Text=T("Arrastra la cabecera de una actividad para moverla. Los nombres de los alumnos se comparten entre las tres evaluaciones.\nSin marcar, se aplica el peso a una nota sobre 10. Con «Ya ponderada», se usa la escala elegida debajo.");
 Set(group.terms[term],false);
 }else{
 tip.Text=T("Nota final = (1.ª evaluación + 2.ª evaluación + 3.ª evaluación) / 3.\nUna evaluación sin notas queda pendiente. Un cero escrito sí cuenta.");
 tip.Text+="\n"+new[]{"Para gardar un modelo ou engadir alumnado ou actividades, abre unha avaliación.","Para guardar una plantilla o añadir alumnos o actividades, abre una evaluación.","Txantiloi bat gordetzeko edo ikasleak edo jarduerak gehitzeko, ireki ebaluazio bat.","Per desar una plantilla o afegir alumnes o activitats, obre una avaluació."}[language];
 summary.Rows.Clear();var scores=new decimal?[3][];var names=group.terms[0].rows;
 string[][] texts=new string[3][];
 for(int k=0;k<3;k++){Set(group.terms[k],false);scores[k]=totals;texts[k]=Enumerable.Range(0,names.Length).Select(i=>V(1,i+3)).ToArray();}
 int count=0;
 for(int i=0;i<names.Length;i++){
 if(String.IsNullOrWhiteSpace(names[i][0])&&texts.All(t=>t[i]=="—"))continue;
 bool complete=scores.All(t=>t[i].HasValue);
 string result=complete?(scores.Sum(t=>t[i].Value)/3m).ToString("0.00",CultureInfo.GetCultureInfo("es-ES")):texts.Any(t=>t[i]==T("Revisar"))?T("Revisar"):T("Pendiente");
 if(complete)count++;
 int row=summary.Rows.Add(names[i][0],texts[0][i],texts[1][i],texts[2][i],result);
 summary.Rows[row].Tag=i;summary[0,row].ToolTipText=group.terms[0].notes[i][0]??"";Grade(summary[5,row],complete?(decimal?)decimal.Parse(result,CultureInfo.GetCultureInfo("es-ES")):null,result==T("Revisar"));
 }
 state.Text=new[]{"Medias calculadas","Medias calculadas","Kalkulatutako batezbestekoak","Mitjanes calculades"}[language]+"   "+count+" / "+summary.RowCount;state.ForeColor=accent;
 }
 status.Text=group.name+"   ·   "+labels[term]+T("   ·   Guardado automático por grupo");
 }
 void RemoveStudent(int row){
 foreach(var b in group.terms){NormalizeNotes(b);b.rows=Without(b.rows,row-3);b.notes=Without(b.notes,row-3);}
 Set(group.terms[term],true);
 }
 void CaptureGroup(){
 if(term>=3)return;
 Book current=Get();group.terms[term]=current;
 foreach(var b in group.terms)if(b!=current){
 Array.Resize(ref b.rows,current.rows.Length);NormalizeNotes(b);
 for(int i=0;i<b.rows.Length;i++){if(b.rows[i]==null)b.rows[i]=new string[b.cols.Length+1];b.rows[i][0]=current.rows[i][0];b.notes[i][0]=current.notes[i][0];}
 }
 }

 bool Ask(string message,string caption=null){return Dialog(message,caption,true);}
 void Notice(string message){Dialog(message,null,false);}
 bool ConfirmFile(string file){
 if(!File.Exists(file))return true;
 string[] prompt={"O ficheiro xa existe. Queres substituílo?","El archivo ya existe. ¿Quieres sustituirlo?","Fitxategia badago lehendik ere. Ordeztu nahi duzu?","El fitxer ja existeix. El vols substituir?"};
 return Ask(prompt[language]+"\n\n"+Path.GetFileName(file));
 }
 bool Dialog(string message,string caption,bool question){
 string[] yes={"Si","Sí","Bai","Sí"},no={"Non","No","Ez","No"};
 using(var f=new Form{Text=caption??Text,Font=Font,Icon=Icon,BackColor=BackColor,ForeColor=ink,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false}){
 int width=Math.Min(500,Screen.FromControl(this).WorkingArea.Width-80);
 int h=Math.Max(54,TextRenderer.MeasureText(message,Font,new Size(width-54,10000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+14);
 h=Math.Min(h,Screen.FromControl(this).WorkingArea.Height-220);
 f.ClientSize=new Size(width,h+92);
 var scroll=new Panel{AutoScroll=true,Left=18,Top=16,Width=width-36,Height=h};
 scroll.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(width-58,0),UseMnemonic=false,Text=message});
 f.Controls.Add(scroll);
 var ok=new Button{Text=question?yes[language]:T("Aceptar"),DialogResult=DialogResult.OK,Left=width-(question?248:128),Top=h+35,Width=110,Height=38,Tag=!question};
 f.Controls.Add(ok);
 Button safe=ok;
 if(question){
 safe=new Button{Text=no[language],DialogResult=DialogResult.Cancel,Left=width-128,Top=h+35,Width=110,Height=38,Tag=true};
 f.Controls.Add(safe);
 }
 if(!Visible){f.StartPosition=FormStartPosition.CenterScreen;f.ShowInTaskbar=true;}f.AcceptButton=safe;f.CancelButton=safe;f.ActiveControl=safe;
 StyleButtons(f);TitleColor(f);
 return (Visible?f.ShowDialog(this):f.ShowDialog())==DialogResult.OK;
 }}

 void Col(string name,int width,bool check=false){
 DataGridViewColumn c=check?(DataGridViewColumn)new DataGridViewCheckBoxColumn():new DataGridViewTextBoxColumn();
 c.HeaderText=name;c.Width=width;c.SortMode=DataGridViewColumnSortMode.NotSortable;g.Columns.Add(c);
 }
 void Set(Book d,bool save){
 busy=true;g.SuspendLayout();g.Rows.Clear();g.Columns.Clear();title.Text=d.title;scale.Checked=d.directTen;
 Col(T("Alumno"),230);Col(T("Total / 10"),110);g.Columns[1].ReadOnly=true;g.Columns[0].Frozen=true;g.Columns[0].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
 for(int j=0;j<d.cols.Length;j++)Col("≡  Nota "+(j+1),135);
 Col(GradeTitle(),145);g.Columns[g.ColumnCount-1].ReadOnly=true;
 g.Columns[1].DisplayIndex=g.ColumnCount-2;g.Rows.Add(d.rows.Length+3);
 for(int i=0;i<3;i++){
 g.Rows[i].Frozen=true;
 g[0,i].Value=new[]{T("Actividad"),T("Peso (%)"),T("Ya ponderada")}[i];g[0,i].ReadOnly=true;
 g.Rows[i].DefaultCellStyle.BackColor=band;
 g.Rows[i].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
 }
 for(int j=0;j<N;j++){
 g[j+2,0].Value=d.cols[j];g[j+2,1].Value=d.weights[j];
 g.Rows[2].Cells[j+2]=new DataGridViewCheckBoxCell{ValueType=typeof(bool),Style=new DataGridViewCellStyle{NullValue=false}};
 g[j+2,2].Value=d.included!=null&&d.included[j];
 }
 for(int i=0;i<d.rows.Length;i++){
 if(i==0)NormalizeNotes(d);
 g[0,i+3].ToolTipText=d.notes[i][0]??"";
 for(int j=0;j<N;j++)g[j+2,i+3].ToolTipText=d.notes[i][j+1]??"";
 g[0,i+3].Value=d.rows[i][0];
 for(int j=0;j<N;j++)g[j+2,i+3].Value=d.rows[i][j+1];
 }
 g.CurrentCell=g[0,3];g.ResumeLayout();busy=false;Changed(save);
 }
 int origin=-1,target=-1;
 Point start;
 static void Shift<T>(T[] a,int from,int to){
 T value=a[from];
 if(from<to)Array.Copy(a,from+1,a,from,to-from);
 else Array.Copy(a,to,a,to+1,from-to);
 a[to]=value;
 }
 void MoveActivity(int from,int to){
 if(from<2||to<2||from>=g.ColumnCount-1||to>=g.ColumnCount-1||from==to)return;
 if(!g.EndEdit())return;
 int row=g.CurrentCell==null?0:g.CurrentCell.RowIndex;
 int first=g.FirstDisplayedScrollingRowIndex;
 Book d=Get();
 Shift(d.cols,from-2,to-2);Shift(d.weights,from-2,to-2);Shift(d.included,from-2,to-2);
 foreach(var note in d.notes)Shift(note,from-1,to-1);
 foreach(var r in d.rows)Shift(r,from-1,to-1);
 Set(d,true);
 if(first>=3)g.FirstDisplayedScrollingRowIndex=first;
 if(row>=3&&!g.Rows[row].Displayed)row=0;
 g.CurrentCell=g[to,row];g.Invalidate();
 }
 void SetupDrag(){
 g.CurrentCellChanged+=(s,e)=>g.Invalidate();
 g.CellPainting+=(sender,e)=>{
 if(e.RowIndex!=-1||e.ColumnIndex<2||e.ColumnIndex>=g.ColumnCount-1||g.CurrentCell==null||g.CurrentCell.ColumnIndex!=e.ColumnIndex)return;
 using(var brush=new SolidBrush(green))e.Graphics.FillRectangle(brush,e.CellBounds);
 e.Paint(e.CellBounds,DataGridViewPaintParts.ContentForeground|DataGridViewPaintParts.Border);
 e.Handled=true;
 };
 g.AllowDrop=true;
 g.Paint+=(s,e)=>{if(target<2||target==origin||target>=g.ColumnCount)return;
 var rect=g.GetColumnDisplayRectangle(target,true);
 int x=target>origin?rect.Right-2:rect.Left+1;
 using(var pen=new Pen(green,4))e.Graphics.DrawLine(pen,x,0,x,g.Height);};
 g.MouseDown+=(s,e)=>{
 var h=g.HitTest(e.X,e.Y);origin=-1;
 if(e.Button==MouseButtons.Left&&h.Type==DataGridViewHitTestType.ColumnHeader&&h.ColumnIndex>=2&&h.ColumnIndex<g.ColumnCount-1){
 var r=g.GetColumnDisplayRectangle(h.ColumnIndex,false);
 if(e.X>r.Left+5&&e.X<r.Right-5){origin=h.ColumnIndex;start=e.Location;g.EndEdit();g.CurrentCell=g[origin,0];}}
 };
 bool dragging=false;
 g.MouseMove+=(s,e)=>{
 if(dragging)return;
 if(e.Button!=MouseButtons.Left){origin=-1;return;}
 if(origin<2||Math.Abs(e.X-start.X)<5)return;
 dragging=true;
 try{g.DoDragDrop("actividad",DragDropEffects.Move);}finally{dragging=false;origin=target=-1;g.Invalidate();}
 };
 int last=0;
 g.DragOver+=(s,e)=>{
 if(!dragging||origin<2)return;
 var pt=g.PointToClient(new Point(e.X,e.Y));
 int left=g.GetColumnDisplayRectangle(0,true).Right;
 if(Environment.TickCount-last>350||last==0){
 int first=g.FirstDisplayedScrollingColumnIndex;
 if(pt.X>g.ClientSize.Width-34&&first>=2&&first<g.ColumnCount-2){g.FirstDisplayedScrollingColumnIndex=first+1;last=Environment.TickCount;}
 else if(pt.X>=left&&pt.X<left+22&&(first>2||first==1)){g.FirstDisplayedScrollingColumnIndex=first==1?g.ColumnCount-2:first-1;last=Environment.TickCount;}
 }
 int c=g.HitTest(pt.X,10).ColumnIndex;
 target=c>=2&&c<g.ColumnCount-1?c:-1;e.Effect=target>=2?DragDropEffects.Move:DragDropEffects.None;g.Invalidate();
 };
 g.DragLeave+=(s,e)=>{target=-1;g.Invalidate();};
 g.DragDrop+=(s,e)=>{if(dragging)MoveActivity(origin,target);};
 g.KeyDown+=(s,e)=>{if(e.Alt&&(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)&&g.CurrentCell!=null){
 int i=g.CurrentCell.ColumnIndex;e.SuppressKeyPress=true;MoveActivity(i,i+(e.KeyCode==Keys.Left?-1:1));}};
 }
  string V(int c,int r){return Convert.ToString(g[c,r].Value);}
 bool P(int c,int r){return Convert.ToBoolean(g[c,r].Value);}
 Book Get(){
 var d=new Book{title=title.Text,directTen=scale.Checked,cols=new string[N],weights=new string[N],rows=new string[g.RowCount-3][],included=new bool[N]};
 for(int j=0;j<N;j++){d.cols[j]=V(2+j,0);d.weights[j]=V(2+j,1);d.included[j]=P(2+j,2);}
 for(int i=0;i<d.rows.Length;i++){
 if(i==0)NormalizeNotes(d);
 d.notes[i][0]=g[0,i+3].ToolTipText;
 for(int j=0;j<N;j++)d.notes[i][j+1]=g[j+2,i+3].ToolTipText;
 d.rows[i]=new string[N+1];d.rows[i][0]=V(0,i+3);
 for(int j=0;j<N;j++){d.rows[i][j+1]=V(2+j,i+3);}
 }return d;
 }
 static TItem[] Without<TItem>(TItem[] values,int index){
 return values.Where((x,i)=>i!=index).ToArray();
 }
 void DeleteActivity(){
 if(term>=3||!g.EndEdit())return;
 int c=g.CurrentCell==null?-1:g.CurrentCell.ColumnIndex;
 if(c<2||c>=g.ColumnCount-1){Notice(new[]{"Selecciona a cabeceira ou unha cela da actividade que queres eliminar.","Selecciona el encabezado o una celda de la actividad que quieres eliminar.","Hautatu ezabatu nahi duzun jardueraren goiburua edo gelaxka bat.","Selecciona la capçalera o una cel·la de l’activitat que vols eliminar."}[language]);return;}
 if(N<=1){Notice(new[]{"Debe quedar polo menos unha actividade.","Debe quedar al menos una actividad.","Gutxienez jarduera bat utzi behar da.","Hi ha de quedar almenys una activitat."}[language]);return;}
 int index=c-2;
 string label=g.Columns[c].HeaderText.Replace("≡","").Trim();
 if(V(c,0).Trim()!="")label+=" · "+V(c,0).Trim();
 var question=new[]{"Queres eliminar «{0}» e todas as súas notas?","¿Eliminar «{0}» y todas sus notas?","«{0}» jarduera eta haren nota guztiak ezabatu nahi dituzu?","Vols eliminar «{0}» i totes les notes d’aquesta activitat?"};
 if(!Ask(string.Format(question[language],label)))return;
 var d=Get();
 d.cols=Without(d.cols,index);d.weights=Without(d.weights,index);d.included=Without(d.included,index);
 for(int i=0;i<d.rows.Length;i++){d.rows[i]=Without(d.rows[i],index+1);d.notes[i]=Without(d.notes[i],index+1);}
 Set(d,true);
 }
 void ResizeBook(int delta){

 var d=Get();int n=N+delta;Array.Resize(ref d.cols,n);Array.Resize(ref d.included,n);Array.Resize(ref d.weights,n);
 if(delta>0){d.cols[n-1]=language==2?n+". jarduera":T("Actividad ")+n;d.weights[n-1]="0";}
 for(int i=0;i<d.rows.Length;i++){Array.Resize(ref d.rows[i],n+1);}
 Set(d,true);if(delta>0)g.CurrentCell=g[n+1,1];
 }
 bool Number(int c,int r,out decimal x){
 bool ok=decimal.TryParse(V(c,r).Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out x)&&Math.Abs(x)<=1000000&&(r!=1||x>=0&&x<=100);
 g[c,r].Style.BackColor=ok?Color.Empty:errorColor;return ok;
 }
 string Percent(string x){return language==2?"% "+x:x+" %";}
 string F(decimal x){return x.ToString("0.############",CultureInfo.GetCultureInfo("es-ES"));}
 void Changed(bool save=true){
 if(busy)return;busy=true;
 g[0,2].Value=scale.Checked?T("Ya ponderada (puntos)"):T("Ya ponderada (décimas)");
 decimal[] w=new decimal[N];bool[] ok=new bool[N];bool invalid=false;
 for(int j=0;j<N;j++){ok[j]=Number(2+j,1,out w[j]);invalid|=!ok[j];}
 decimal sum=w.Sum();
 state.Text=invalid?T("Revisa los pesos (0 a 100)"):T("Peso total   ")+Percent(F(sum))+(sum==100?"":T("   ·   Sin ajustar a 100 %"));
 PlaceWeight();
 state.ForeColor=!invalid&&sum==100?accent:warning;
 totals=new decimal?[g.RowCount-3];for(int i=3;i<g.RowCount;i++){
 decimal total=0;bool any=false,bad=false;
 for(int j=0;j<N;j++){
 int c=2+j;decimal x;if(V(c,i).Trim()==""){g[c,i].Style.BackColor=Color.Empty;continue;}
 any=true;bool p=P(c,2);if(!Number(c,i,out x)||(!p&&!ok[j]))bad=true;else total+=p?(scale.Checked?x:x/10m):x*w[j]/100;
 }
 if(any&&!bad)totals[i-3]=total;g[1,i].Value=bad?T("Revisar"):any?F(total):"—";g[1,i].Style.BackColor=bad?errorColor:mint;Grade(g[g.ColumnCount-1,i],totals[i-3],bad);
 }
 busy=false;if(save){dirty=true;Auto();}else status.Text=T("Intro baja a la fila siguiente. Las casillas vacías no suman. Los cambios se guardan en este equipo.");
 }
 void Write(string file){vault.Save(file,System.Text.Encoding.UTF8.GetBytes(json.Serialize(group)),true);}
 bool Auto(){try{dirty=true;CaptureGroup();Record();SaveLocal();dirty=false;status.Text=T("Guardado en este equipo   ·   Intro baja una fila. Las casillas vacías no suman.");return true;}catch{status.Text=T("No se pudo guardar automáticamente. Usa Guardar copia.");return false;}}
 Book ReadLegacy(string contents){
 var d=json.Deserialize<Book>(contents);int n=d.cols.Length;
 if(n<1||d.rows.Length<1||d.rows.Any(r=>r.Length!=n+1))throw new InvalidDataException();
 if(d.weights==null)d.weights=Enumerable.Repeat("100",n).ToArray();
 if(d.weights.Length!=n||d.direct!=null&&(d.direct.Length!=d.rows.Length||d.direct.Any(r=>r.Length!=n)))throw new InvalidDataException();
 if(d.included!=null&&d.included.Length!=n)throw new InvalidDataException();
 if(d.included==null)d.included=new bool[n];
 if(d.direct!=null)for(int j=0;j<n;j++){
 bool yes=false,no=false;
 for(int i=0;i<d.rows.Length;i++)if(!String.IsNullOrWhiteSpace(d.rows[i][j+1])){if(d.direct[i][j])yes=true;else no=true;}
 if(!yes)continue;
 if(!no){d.included[j]=true;continue;}
 d.cols=d.cols.Concat(new[]{d.cols[j]+T(" (ya ponderada)")}).ToArray();
 d.weights=d.weights.Concat(new[]{"0"}).ToArray();
 d.included=d.included.Concat(new[]{true}).ToArray();
 for(int i=0;i<d.rows.Length;i++){
 var row=d.rows[i];bool move=d.direct[i][j];
 d.rows[i]=row.Concat(new[]{move?row[j+1]:""}).ToArray();
 if(move)d.rows[i][j+1]="";
 }
 }
 return d;
 }
 bool ConfirmWeights(bool copy){
 if(!g.EndEdit())return false;
 var warnings=new List<string>();
 for(int k=0;k<3;k++){
 if(!copy&&term!=3&&k!=term)continue;
 string[] weights=k==term?Get().weights:group.terms[k].weights;
 decimal total=0;
 foreach(string raw in weights){
 decimal x;
 if(decimal.TryParse((raw??"").Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out x)&&x>0)
 total=decimal.MaxValue-total<x?decimal.MaxValue:total+x;
 }
 if(total>100m)warnings.Add(labels[k]+"   ·   "+Percent(F(total)));
 }
 if(warnings.Count==0)return true;
 string intro=new[]{"A suma dos pesos supera o 100 %.","La suma de los pesos supera el 100 %.","Pisuen batura % 100etik gorakoa da.","La suma dels pesos supera el 100 %."}[language];
 string question=copy?new[]{"Queres gardar a copia de todas formas?","¿Quieres guardar la copia de todos modos?","Hala ere, kopia gorde nahi duzu?","Vols desar la còpia igualment?"}[language]:new[]{"Queres exportar o PDF de todas formas?","¿Quieres exportar el PDF de todos modos?","Hala ere, PDFa esportatu nahi duzu?","Vols exportar el PDF igualment?"}[language];
 return Ask(intro+"\n\n"+string.Join("\n",warnings)+"\n\n"+question,copy?T("Guardar copia"):T("Exportar a PDF"));
 }
 void SaveCopy(){if(!ConfirmWeights(true))return;using(var f=new SaveFileDialog{OverwritePrompt=false,Title=T("Guardar copia"),DefaultExt="moucho",Filter=T("Grupo con las tres evaluaciones|*.json").Replace("*.json","*.moucho"),FileName=String.Concat(group.name.Split(Path.GetInvalidFileNameChars()))+".moucho"}){if(f.ShowDialog(this)!=DialogResult.OK)return;
 if(!String.Equals(Path.GetExtension(f.FileName),".moucho",StringComparison.OrdinalIgnoreCase))f.FileName+=".moucho";
 if(Path.GetDirectoryName(f.FileName).Equals(folder,StringComparison.OrdinalIgnoreCase)){Notice(L("Escolle outro cartafol.","Elige otra carpeta.","Aukeratu beste karpeta bat.","Tria una altra carpeta."));return;}
 if(ConfirmFile(f.FileName))try{CaptureGroup();Write(f.FileName);}catch(Exception e){Notice(new[]{"Non se puido gardar a copia.","No se pudo guardar la copia.","Ezin izan da kopia gorde.","No s’ha pogut desar la còpia."}[language]+"\n"+e.Message);}}
 } void OpenCopy(){using(var f=new OpenFileDialog{Title=T("Abrir copia"),Filter=T("Cuaderno de notas|*.json").Replace("*.json","*.moucho")+"|JSON|*.json"})if(f.ShowDialog(this)==DialogResult.OK)try{
 var data=String.Equals(Path.GetExtension(f.FileName),".json",StringComparison.OrdinalIgnoreCase)?ParseGroup(File.ReadAllText(f.FileName)):OpenEncrypted(f.FileName,true);
 if(data!=null)NewGroup(data);}catch{Notice(T("No se pudo abrir la copia."));}}
 static string CoursePdfName(string course){
 string name=String.Join("-",course.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd(' ','.');
 if(name.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4).TrimEnd(' ','.');
 if(name.Length==0)name="Iria";
 if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))name="_"+name;
 return name+".pdf";
 }
 void ExportPdf(){
 if(!ConfirmWeights(false))return;
 using(var dlg=new SaveFileDialog{OverwritePrompt=false,Title=T("Exportar a PDF"),Filter=T("Documento PDF|*.pdf"),DefaultExt="pdf",FileName=CoursePdfName(group.name)}){
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;
 if(!String.Equals(Path.GetExtension(dlg.FileName),".pdf",StringComparison.OrdinalIgnoreCase))dlg.FileName+=".pdf";
 if(!ConfirmFile(dlg.FileName)||!Ask(L("O PDF conterá as notas sen cifrar. Queres continuar?","El PDF contendrá las notas sin cifrar. ¿Quieres continuar?","PDFko notak ez dira zifratuko. Jarraitu nahi duzu?","El PDF contindrà les notes sense xifrar. Vols continuar?")))return;
 try{BuildPdf(dlg.FileName);status.Text=T("PDF guardado en ")+dlg.FileName;}
 catch(Exception ex){Notice(T("No se pudo exportar el PDF. ")+ex.Message);}
 }}
 static void Put(Stream f,string s){var bytes=System.Text.Encoding.ASCII.GetBytes(s);f.Write(bytes,0,bytes.Length);}
 void BuildPdf(string file){
 bool final=term==3;
 var rows=final?summary.Rows.Cast<DataGridViewRow>().Select(r=>r.Cells.Cast<DataGridViewCell>().Select(c=>Convert.ToString(c.Value)).ToArray()).ToList():
 Enumerable.Range(3,g.RowCount-3).Where(i=>V(1,i)!="—"||!String.IsNullOrWhiteSpace(V(0,i))).Select(i=>Enumerable.Range(0,g.ColumnCount).Select(j=>V(j,i)).ToArray()).ToList();
 if(rows.Count==0)throw new InvalidOperationException(T("La pestaña está vacía."));
 int across=final?1:(N+6)/7,down=(rows.Count+16)/17,count=across*down;
 string tmp=file+"."+Guid.NewGuid()+".tmp";
 try{
 using(var f=File.Create(tmp)){
 var offsets=new List<long>();
 Action<string> obj=s=>{offsets.Add(f.Position);Put(f,offsets.Count+" 0 obj\n"+s+"\nendobj\n");};
 Put(f,"%PDF-1.4\n");obj("<< /Type /Catalog /Pages 2 0 R >>");
 obj("<< /Type /Pages /Count "+count+" /Kids ["+String.Join(" ",Enumerable.Range(0,count).Select(i=>(3+i*3)+" 0 R"))+"] >>");
 for(int page=0;page<count;page++){
 int first=page%across*7,start=page/across*17,n=final?3:Math.Min(7,N-first);
 using(var bmp=new Bitmap(2526,1785))
 using(var ctx=Graphics.FromImage(bmp))
 using(var navy=new SolidBrush(Color.FromArgb(29,51,75)))
 using(var teal=new SolidBrush(Color.FromArgb(5,108,94)))
 using(var pale=new SolidBrush(Color.FromArgb(224,245,239)))
 using(var stripe=new SolidBrush(Color.FromArgb(239,244,249)))
 using(var font=new Font("Segoe UI",10,FontStyle.Regular,GraphicsUnit.Pixel))
 using(var bold=new Font("Segoe UI",10,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var heading=new Font("Segoe UI",20,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
 ctx.Clear(Color.White);ctx.ScaleTransform(3,3);ctx.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 Action<string,Font,Brush,float,float,float,float,bool> draw=(s,face,color,x,y,w,h,left)=>{
 fmt.Alignment=left?StringAlignment.Near:StringAlignment.Center;
 var box=new RectangleF(x+3,y,w-6,h);
 s=s??"";
 float size=face.Size;
 while(size>6){
 using(var test=new Font(face.FontFamily,size,face.Style,GraphicsUnit.Pixel)){
 if(ctx.MeasureString(s,test,(int)box.Width).Height<=h+1)break;
 }size-=0.5f;}
 using(var actual=new Font(face.FontFamily,size,face.Style,GraphicsUnit.Pixel))ctx.DrawString(s,actual,color,box,fmt);
 };
 draw(T("CUADERNO DE NOTAS DE IRIA"),bold,teal,25,12,400,18,true);
 draw(group.name,heading,navy,25,30,545,36,true);
 draw(labels[term],heading,teal,573,30,244,36,false);
 ctx.FillRectangle(navy,25,74,792,54);
 draw(T("Alumno"),bold,Brushes.White,30,74,184,54,true);
 float width=410f/n;
 for(int j=0;j<n;j++){
 int c=first+j+2;
 string label=final?labels[j]:V(c,0);
 draw(label,bold,Brushes.White,215+j*width,74,width,final?54:33,false);
 if(!final)draw(Percent(V(c,1))+(P(c,2)?" *":""),font,Brushes.White,215+j*width,106,width,20,false);
 }
 ctx.FillRectangle(teal,625,74,192,54);draw(GradeTitle(),bold,Brushes.White,717,74,100,54,false);
 draw(final?T("Nota final / 10"):T("Total / 10"),bold,Brushes.White,625,74,92,54,false);
 for(int i=start;i<Math.Min(start+17,rows.Count);i++){
 var r=rows[i];int y=128+(i-start)*24;
 if(i%2==1)ctx.FillRectangle(stripe,25,y,700,24);
 ctx.FillRectangle(pale,625,y,92,24);
 draw(r[0],font,navy,30,y,184,24,true);
 for(int j=0;j<n;j++)draw(r[final?j+1:first+j+2],font,navy,215+j*width,y,width,24,false);
 draw(r[final?4:1],bold,teal,625,y,92,24,false);
 string grade=r[r.Length-1];int ix=Array.IndexOf(Grades(),grade);
 using(var bg=new SolidBrush(ix<0?Color.White:ColorTranslator.FromHtml(lightBg[ix])))
 using(var fg=new SolidBrush(ix<0?Color.Black:ColorTranslator.FromHtml(lightFg[ix]))){
 ctx.FillRectangle(bg,717,y,100,24);draw(grade,bold,fg,717,y,100,24,false);}
 }
 ctx.DrawLine(Pens.LightGray,25,543,817,543);
 draw(final?T("Media de las tres evaluaciones."):(across>1?T("Actividades ")+(first+1)+"–"+(first+n)+" / "+N+T(". El total incluye todas.   "):"")+(language==2?(scale.Checked?"* Haztatutako nota puntutan.":"* Haztatutako nota hamarrenetan."):T("* Nota ya ponderada en ")+(scale.Checked?T("puntos."):T("décimas."))),font,navy,25,547,610,28,true);
 draw((language==2?(page+1)+". orrialdea / "+count:T("Página ")+(page+1)+" de "+count),font,navy,696,547,121,28,false);
 int id=3+page*3;
 obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /XObject << /Im "+(id+2)+" 0 R >> >> /Contents "+(id+1)+" 0 R >>");
 string ops="q 842 0 0 595 0 0 cm /Im Do Q";
 obj("<< /Length "+ops.Length+" >>\nstream\n"+ops+"\nendstream");
 using(var ms=new MemoryStream()){
 bmp.Save(ms,System.Drawing.Imaging.ImageFormat.Jpeg);
 offsets.Add(f.Position);Put(f,(id+2)+" 0 obj\n<< /Type /XObject /Subtype /Image /Width 2526 /Height 1785 /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+ms.Length+" >>\nstream\n");
 ms.WriteTo(f);Put(f,"\nendstream\nendobj\n");
 }
 }}
 long xref=f.Position;Put(f,"xref\n0 "+(offsets.Count+1)+"\n0000000000 65535 f \n");
 foreach(long p in offsets)Put(f,p.ToString("D10")+" 00000 n \n");
 Put(f,"trailer\n<< /Size "+(offsets.Count+1)+" /Root 1 0 R >>\nstartxref\n"+xref+"\n%%EOF\n");
 }
 if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }

 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
 using(var app=new Notes(false)){if(app.ready)Application.Run(app);}}}
