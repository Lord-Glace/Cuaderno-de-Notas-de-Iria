'use strict';
const $=id=>document.getElementById(id),esc=v=>String(v==null?'':v).replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';'),clone=x=>JSON.parse(JSON.stringify(x)),str=JSON.stringify;
const uid=()=>Array.from(crypto.getRandomValues(new Uint8Array(16)),x=>x.toString(16).padStart(2,'0')).join(''),num=v=>Number(String(v).trim().replace(',','.')),fmt=x=>x==null?'—':Number(x.toFixed(2)).toString().replace('.',','),pad=n=>('0'+n).slice(-2),iso=d=>d.getFullYear()+'-'+pad(d.getMonth()+1)+'-'+pad(d.getDate());
let db,dirty=false,rev='',past=[],future=[],page=0,term=0,month=new Date(),busy=false,timer,submit;
month.setDate(1);
function t(k){return (words[k]||[])[['gl','eu','ca'].indexOf(db.locale)]||k}
function book(){return {title:'',cols:[t('Examen'),t('Trabajo'),t('Tareas')],weights:['50','30','20'],included:[false,false,false],directTen:false,rows:[],notes:[]}}
function group(name){return {name,terms:[book(),book(),book()]}}
function addRow(g,name){for(let b of g.terms){b.rows.push([name,...b.cols.map(()=>'')]);b.notes.push(b.rows[0].map(()=>''))}}
function active(){return db.items.filter(x=>x.day==='')}
function G(){return active().find(x=>x.id===db.selected).data}
function B(){return G().terms[term]}
function init(){db={format:'Curuxa-1',theme:'claro',locale:'gl',tab:0,calendar:{},items:[],selected:uid()};let g=group('Grupo 1');addRow(g,'');db.items.push({day:'',id:db.selected,data:g})}
function validate(d){
 if(!d||!Number.isInteger(d.tab)||d.tab<0||d.tab>4||d.format!=='Curuxa-1'||!['gl','es','ca','eu'].includes(d.locale)||!['negro','oscuro','claro'].includes(d.theme)||!d.items.some(x=>x.day===''&&x.id===d.selected))throw Error();
 d.calendar=d.calendar||{};
 if(d.reminders){
 if(typeof d.reminders!=='object'||Array.isArray(d.reminders))throw Error();
 for(let [k,v] of Object.entries(d.reminders))if(!d.calendar[k]||typeof v!=='string'||!/^(?:\d{4}-\d{2}-\d{2}T)?([01][0-9]|2[0-3]):[0-5][0-9]$/.test(v))delete d.reminders[k]
 }
 let keys=new Set();
 for(let x of d.items){
 if(!/^[a-f0-9]{32}$/.test(x.id)||typeof x.day!=='string'||(x.day&&!/^\d{4}-\d\d-\d\d$/.test(x.day))||keys.has(x.id+x.day)||!x.data.name||x.data.terms.length!==3)throw Error();keys.add(x.id+x.day);
 for(let b of x.data.terms){
 if(!Array.isArray(b.cols)||!b.cols.length||b.cols.length>1000||!b.rows.length||b.rows.length!==x.data.terms[0].rows.length||b.weights.length!==b.cols.length||b.rows.some(r=>r.length!==b.cols.length+1))throw Error();
 b.included=b.included||b.cols.map(()=>false);b.notes=b.notes||b.rows.map(r=>r.map(()=>''));
 if(b.included.length!==b.cols.length||b.notes.length!==b.rows.length||b.notes.some(r=>r.length!==b.cols.length+1))throw Error();
 }
 }return d
}
function toast(v){$('toast').textContent=v;clearTimeout(timer);timer=setTimeout(()=>$('toast').textContent='',3600)}
let scheduled='';
function updateAlarms(){
 let current=str(db.reminders||{});
 if(scheduled!==current&&typeof Iria.reschedule==='function'){Iria.reschedule();scheduled=current}
}
let sequence=0,flight=null,syncTimer=0,paused=false,autoStatus='';
function syncLabel(){
 return autoStatus||t(dirty?'Cambios pendientes':Iria.remembered()?'Automática activa':'Copia cifrada')
}
function updateLabel(value){
 autoStatus=value;
 if($('syncLabel'))$('syncLabel').textContent=syncLabel()
}
function soon(ms=3000){
 clearTimeout(syncTimer);
 syncTimer=setTimeout(()=>automatic(false),ms)
}
function editing(){
 return busy||submit||document.hidden||['INPUT','TEXTAREA','SELECT'].includes(document.activeElement.tagName)
}
function automatic(leaving){
 if(paused||flight||busy||!Iria.connected()||!Iria.remembered())return;
 if(!leaving&&editing()&&(!dirty||document.hidden)){if(!document.hidden)soon(4000);return}
 if(leaving&&!dirty)return;
 flight={seq:sequence,base:rev,dirty};
 updateLabel(t('Sincronizando…'));
 Iria.sync('auto','','',str(db),(dirty?'+':'-')+rev)
}
function autoResult(kind,data,sha){
 let job=flight;flight=null;if(!job)return;
 try{
 if(job.base!==rev){soon();return}
 if(kind==='push'){
  rev=sha;
  if(job.seq===sequence)dirty=false;
  persist(false);updateLabel(dirty?'':t('Sincronizado'));
  if(dirty)soon();return
 }
 if(kind==='error'){updateLabel(t('Revisar')+' · '+t('Sincronización'));return}
 if(kind==='conflict'||kind==='download'&&dirty){
  paused=true;updateLabel(t('Revisar cambios'));
  toast(t('Cambios en ambos dispositivos')+' · '+t('Archivo'));return
 }
 if(kind==='download'){
  if(editing()||sequence!==job.seq){soon();return}
  let was=page,idx=term,old=active().find(x=>x.id===db.selected).data.name;
  let incoming=validate(JSON.parse(data));
  let same=incoming.items.find(x=>x.day===''&&x.data.name===old);
  if(same)incoming.selected=same.id;
  replaceAll(incoming,sha,true);term=idx;go(was);updateLabel(t('Sincronizado'));toast(t('Sincronizado'))
 }
 }catch(e){paused=true;updateLabel(t('Revisar'));toast(t('Error'))}
}
function persist(track=true){if(!Iria.save(str({db,rev,dirty}))){alert(t('Error al guardar'));throw Error()}updateAlarms();if(track&&dirty){sequence++;if(!paused){autoStatus='';soon()}}}
function state(){return {d:str(db),term,page,m:+month}}
function change(fn,refresh=true){let old=state();try{fn();dirty=true;persist()}catch(e){db=JSON.parse(old.d);render();throw e}past.push(old);if(past.length>10)past.shift();future=[];if(refresh)render()}
function travel(next){let from=next?future:past;if(!from.length)return;let x=from.pop();(next?past:future).push(state());db=JSON.parse(x.d);month=new Date(x.m);page=x.page;term=x.term;dirty=true;persist();render()}
function backup(){let day=iso(new Date()),id=db.selected;db.items=db.items.filter(x=>x.id!==id||x.day!==day);db.items.push({id,day,data:clone(G())});let arr=db.items.filter(x=>x.id===id&&x.day).sort((a,b)=>b.day.localeCompare(a.day));db.items=db.items.filter(x=>!arr.slice(15).includes(x))}
function mark(){backup()}
function btn(text,js,c=''){return '<button class="'+c+'" onclick="'+js+'">'+text+'</button>'}
function field(name,id,val='',type='text'){return '<label>'+t(name)+'<input autocomplete="off" type="'+type+'" id="'+id+'" value="'+esc(val)+'"></label>'}
function check(name,id,v){return '<label class="check"><input type="checkbox" id="'+id+'" '+(v?'checked':'')+'>'+t(name)+'</label>'}
function select(items,value,js){return '<select onchange="'+js+'">'+items.map(([v,k])=>'<option value="'+esc(v)+'" '+(value===v?'selected':'')+'>'+esc(k)+'</option>').join('')+'</select>'}
function closeBox(){$('overlay').innerHTML='';submit=null}
function back(){if(busy)return true;if(submit){closeBox();return true}if(page){go(0);return true}return false}
function box(title,html,fn,ok='Guardar',style=''){$('overlay').innerHTML='<div class="sheet '+style+'"><div><h2>'+esc(title)+'</h2>'+html+'<footer>'+btn(t('Cancelar'),'closeBox()')+btn(t(ok),'accept()','primary')+'</footer></div></div>';submit=fn}
function accept(){if(submit&&submit()!==false)closeBox()}
function go(p){page=p;window.scrollTo(0,0);render()}
function pick(i){term=i;db.tab=i;persist();render()}
function render(){
 if(Iria.lockLanguage)Iria.lockLanguage(db.locale);
 document.documentElement.lang=db.locale;document.body.className=db.theme;
 let names=['Notas','Final','Calendario','Archivo'],icons=['▤','◎','▦','☰'];
 $('app').innerHTML='<header><img src="buho.png"><b>'+t('Cuaderno de Notas de Iria')+'</b><button onclick="travel(false)" '+(past.length?'':'disabled')+'>↶</button><button onclick="travel(true)" '+(future.length?'':'disabled')+'>↷</button>'+btn('⚙','settings()')+'</header><main id="main"></main><nav>'+names.map((k,i)=>btn('<strong>'+icons[i]+'</strong>'+t(k),'go('+i+')',i===page?'active':'')).join('')+'</nav>';
 $('main').innerHTML=(page<2?'<div class="row">'+select(active().map(x=>[x.id,x.data.name]),db.selected,'db.selected=this.value;persist();render()')+btn('···','editGroup(false)','fit')+btn('＋ '+t('Grupo'),'editGroup(true)','fit')+'</div>':'')+[grades,finalView,calendar,files][page]();
}
function editGroup(create){box(t(create?'Nuevo grupo':'Grupo'),field('Nombre','name',create?'':G().name)+(create?'':groupTools()+btn(t('Eliminar grupo'),'deleteGroup()','danger')),()=>{
 let name=$('name').value.trim();if(!name||active().some(x=>(create||x.id!==db.selected)&&x.data.name===name)){toast(t('Revisar'));return false}
 change(()=>{if(create){let g=group(name);addRow(g,'');db.selected=uid();db.items.push({id:db.selected,day:'',data:g})}else G().name=name})
},'Guardar',create?'':'groupPanel')}
function deleteGroup(){if(!confirm(t('Eliminar grupo')+' · '+G().name+'?')||prompt(t('Escribe el nombre exacto'))!==G().name)return;change(()=>{backup();db.items=db.items.filter(x=>x.id!==db.selected||x.day);if(!active().length){let g=group('Grupo 1');addRow(g,'');db.items.push({id:uid(),day:'',data:g})}db.selected=active()[0].id});closeBox()}
function score(b,i){let any=false,sum=0;for(let j=0;j<b.cols.length;j++){let v=b.rows[i][j+1];if(v==null||String(v).trim()==='')continue;any=true;let n=num(v);sum+=b.included[j]?n/(b.directTen?1:10):n*num(b.weights[j])/100}return any?Math.round(sum*1e10)/1e10:null}
function rank(v){if(v==null)return '—';let i=!Number.isFinite(v)||v<0||v>10?-1:v<5?0:v<6?1:v<7?2:v<9?3:4;return '<span class="grade g'+Math.max(0,i)+'">'+t(i<0?'Revisar':['Insuficiente','Suficiente','Bien','Notable','Sobresaliente'][i])+'</span>'}
function total(v){return '<div class="score">'+fmt(v)+'</div>'+rank(v)}
function weight(b){return b.weights.reduce((x,v)=>x+num(v),0)}
function student(i,create=false){let b=B(),r=b.rows[i];box(t('Alumno'),field('Nombre','name',create?'':r[0])+'<label>'+t('Observaciones')+'</label><textarea rows="4" id="obs">'+esc(create?'':b.notes[i][0])+'</textarea>'+(create?'':btn(t('Eliminar alumno'),'delStudent('+i+')','danger')),()=>{
 let name=$('name').value.trim(),note=$('obs').value.trim();if(!name&&create)return false;if(create&&b.rows.length===1&&b.rows[0].every(v=>!v)&&G().terms.every(x=>x.rows[0].every(v=>!v)&&x.notes[0].every(v=>!v))){create=false;i=0}
 change(()=>{mark();if(create){i=b.rows.length;addRow(G(),name)}for(let a of G().terms){a.rows[i][0]=name;a.notes[i][0]=note}})
})}
function delStudent(i){if(!confirm(t('Eliminar alumno')+'?'))return;change(()=>{mark();for(let b of G().terms){b.rows.splice(i,1);b.notes.splice(i,1)}if(!B().rows.length)addRow(G(),'')});closeBox()}
function activity(j){let b=B(),newCol=j===b.cols.length;box(t('Actividad'),field('Nombre','name',b.cols[j]||'')+field('Peso (%)','weight',b.weights[j]||'0')+check('Ya ponderada','inc',b.included[j])+check('Puntos en vez de décimas para toda la evaluación','points',b.directTen)+(newCol?'':'<div class="row">'+(j?btn('←','move('+j+',-1)'):'')+(j<b.cols.length-1?btn('→','move('+j+',1)'):'')+(b.cols.length>1?btn(t('Eliminar'),'move('+j+',0)','danger'):'')+'</div>'),()=>{
 let n=$('name').value.trim(),v=num($('weight').value);if(!n||!(v>=0&&v<=100)){toast(t('Revisar'));return false}
 change(()=>{mark();if(newCol)for(let row of [...b.rows,...b.notes])row.push('');b.cols[j]=n;b.weights[j]=String(v);b.included[j]=$('inc').checked;b.directTen=$('points').checked})
})}
function move(j,dir){if(!dir&&!confirm(t('Eliminar')+'?'))return;change(()=>{mark();let b=B();function shift(arr,k){let v=arr.splice(k,1)[0];if(dir)arr.splice(k+dir,0,v)}for(let a of [b.cols,b.weights,b.included])shift(a,j);for(let r of [...b.rows,...b.notes])shift(r,j+1)});closeBox()}
function note(i,j){let b=B();box(b.cols[j]+' · '+b.rows[i][0],'<textarea rows="6" id="obs">'+esc(b.notes[i][j+1])+'</textarea>',()=>change(()=>{mark();b.notes[i][j+1]=$('obs').value.trim()}))}
function grade(el,i,j){
 let b=B(),v=el.value.trim(),n=num(v);if(!Number.isFinite(n)||n<0||n>(b.included[j]&&!b.directTen?100:10)){toast(t('Revisar'));el.value=b.rows[i][j+1];return}
 change(()=>{mark();b.rows[i][j+1]=v},false);$('s'+i).innerHTML=total(score(b,i))
}
function grades(){let b=B(),w=weight(b);
return '<div class="row tabs">'+[0,1,2].map(i=>btn((i+1)+' · '+t('Eval.'),'pick('+i+')',term===i?'on':'')).join('')+'</div><div class="row">'+btn('＋ '+t('Alumno'),'student(-1,true)')+btn('＋ '+t('Actividad'),'activity('+b.cols.length+')','primary')+'</div><div class="stripe">'+t('Peso total')+' · '+fmt(w)+' % '+(w!==100?' ⚠ '+t('Revisar'):'')+'</div><div class="scroll"><table><thead><tr><th>'+t('Alumno')+'</th>'+b.cols.map((c,j)=>'<th>'+btn(esc(c)+'<br>'+esc(b.weights[j])+' %'+(b.included[j]?' · '+(b.directTen?t('Puntos'):t('Décimas')):''),'activity('+j+')')+'</th>').join('')+'<th>Total / 10</th></tr></thead><tbody>'+b.rows.map((r,i)=>'<tr><td>'+btn(esc(r[0]||t('Nombre')+' +'),'student('+i+')',b.notes[i][0]?'flag':'')+'</td>'+b.cols.map((_,j)=>'<td><div class="'+(b.notes[i][j+1]?'flag':'')+'"><input aria-label="'+esc(b.cols[j])+'" inputmode="decimal" value="'+esc(r[j+1])+'" onchange="grade(this,'+i+','+j+')" onfocus="this.select()"><button style="min-height:22px;padding:0;color:var(--mute)" onclick="note('+i+','+j+')">✎</button></div></td>').join('')+'<td id="s'+i+'">'+total(score(b,i))+'</td></tr>').join('')+'</tbody></table></div><p class="sub">'+t('Toca el nombre o la actividad para editar. Usa ✎ para anotar.')+'</p>'}
function finalView(){return '<h2 style="margin-top:20px">'+t('Nota final')+'</h2><p class="sub">'+t('Media de las tres evaluaciones completas')+'</p>'+B().rows.map((r,i)=>{let a=G().terms.map(b=>score(b,i)),v=a.includes(null)?null:a.reduce((x,y)=>x+y)/3;return '<div class="card row"><div>'+btn(esc(r[0]||'—'),'student('+i+')')+'<p>'+a.map(fmt).join(' · ')+'</p></div><div style="text-align:right">'+total(v)+'</div></div>'}).join('')}
function shiftMonth(k){month=k?new Date(month.getFullYear(),month.getMonth()+k,1):new Date();month.setDate(1);render()}
function openReminder(){
 let key=Iria.takeDay();if(!key||!db.calendar[key])return;
 let date=new Date(key+'T12:00');month=new Date(date.getFullYear(),date.getMonth(),1);go(2);day(date.getDate())
}
function day(n){
 let d=new Date(month.getFullYear(),month.getMonth(),n),key=iso(d),old=(db.reminders||{})[key]||'';
 let now=new Date(Date.now()+120000),alertDate=old.includes('T')?old.slice(0,10):key,clock=old.slice(-5)||(key===iso(now)?pad(now.getHours())+':'+pad(now.getMinutes()):'09:00');
 let html='<textarea rows="4" id="obs">'+esc(db.calendar[key])+'</textarea>'+check('Notificar','notify',!!old)+
 '<div id="when"><label>'+t('Fecha del aviso')+'<input type="date" id="alertDate" value="'+esc(alertDate)+'"></label><label>'+t('Hora')+'<input type="time" id="clock" value="'+esc(clock)+'"></label>'+
 (!Iria.notifications()?btn(t('Permitir notificaciones'),'Iria.alarmSettings(false)'):'')+
 (!Iria.precise()?'<p class="sub">'+t('Android puede retrasar el aviso.')+'</p>'+btn(t('Permitir alarmas exactas'),'Iria.alarmSettings(true)'):'')+'</div>';
 if(db.calendar[key])html+=btn(t('Eliminar'),"$('obs').value='';$('notify').checked=false;accept()",'danger');
 box(d.toLocaleDateString(db.locale,{day:'numeric',month:'long',year:'numeric'}),html,()=>{
  let v=$('obs').value.trim(),date=$('alertDate').value,time=$('clock').value;
  let at=$('notify').checked&&date&&time?(date===key?time:date+'T'+time):'';
  if($('notify').checked&&(!v||!at)){toast(t('Escribe una nota y elige fecha y hora'));return false}
  if(at&&at!==old&&!(new Date(date+'T'+time).getTime()>Date.now())){toast(t('Elige una fecha y hora futuras'));return false}
  change(()=>{
   if(v)db.calendar[key]=v;else delete db.calendar[key];
   if(!db.reminders)db.reminders={};
   if(at)db.reminders[key]=at;else delete db.reminders[key]
  });
  if(at&&!Iria.notifications())Iria.permission()
 });
 let toggle=()=>$('when').hidden=!$('notify').checked;
 $('notify').onchange=toggle;toggle()
}
function calendar(){
 let start=(month.getDay()+6)%7,days=new Date(month.getFullYear(),month.getMonth()+1,0).getDate(),events='';
 let grid=Array.from({length:7},(_,i)=>'<small>'+new Date(2024,0,i+1).toLocaleDateString(db.locale,{weekday:'short'})+'</small>').join('')+'<i></i>'.repeat(start);
 for(let i=1;i<=days;i++){let d=new Date(month.getFullYear(),month.getMonth(),i),v=db.calendar[iso(d)],act='day('+i+')';grid+=btn(i,act,(v?'marked flag ':'')+(iso(d)===iso(new Date())?'today':''));if(v)events+=btn('<b>'+i+'</b><span>'+((db.reminders||{})[iso(d)]?'<strong>⏰ '+esc(db.reminders[iso(d)])+'</strong><br>':'')+esc(v)+'</span>',act,'entry')}
 return '<div class="row">'+btn('←','shiftMonth(-1)','fit')+'<h1 style="text-align:center">'+month.toLocaleDateString(db.locale,{month:'long',year:'numeric'})+'</h1>'+btn('→','shiftMonth(1)','fit')+'</div><div class="grid">'+grid+'</div>'+btn(t('Hoy'),'shiftMonth(0)')+events
}
function settings(){box(t('Ajustes'),'<label>'+t('Idioma')+'</label>'+select([['gl','Galego'],['eu','Euskara'],['ca','Català'],['es','Español']],db.locale,'')+'<label>'+t('Tema')+'</label>'+select(['claro','oscuro','negro'].map((x,i)=>[x,t(['Claro','Oscuro','Negro'][i])]),db.theme,'')+'<p class="sub">'+t('Evita mostrar datos del alumnado.')+'</p>'+btn(t('Permitir capturas durante 1 minuto'),'capture()'),()=>{let a=$('overlay').querySelectorAll('select');if(db.locale!==a[0].value||db.theme!==a[1].value)dirty=true;db.locale=a[0].value;db.theme=a[1].value;persist();render()})}
function groupTools(){return '<details><summary>'+t('Archivo')+'</summary><section>'+btn(t('Guardar copia')+' · .moucho',"file('group')")+btn(t('Abrir copia')+' · .moucho',"file('readGroup')")+btn(t('Restaurar copia'),"restore()")+btn(t('Guardar plantilla'),"file('template')")+btn(t('Cargar plantilla'),"file('readTemplate')")+btn('PDF · '+t('Notas'),"pdf(false)")+btn('PDF · '+t('Nota final'),"pdf(true)")+ '</section></details>'}
function files(){
 let linked=Iria.connected();
 let account=linked?btn(t('Desconectar'),'disconnect()'):btn(t('Crear cuenta de GitHub'),'Iria.github(0)')+btn(t('Crear Cuaderno-Data'),'setupRepo()')+btn('Token',"ask('connect')");
 return '<h2>'+t('Archivo')+'</h2><section><h1>'+t('Cuaderno')+'</h1><p class="sub">'+t('Todos los grupos, evaluaciones y calendario')+'</p>'+
 (linked?btn('↻ '+t('Sincronizar todo'),'syncAll()','primary'):btn(t('Activar sincronización'),'deviceStart()','primary'))+
 '<p class="sub">'+(linked?esc(Iria.login())+'/Cuaderno-Data · <span id="syncLabel">'+esc(syncLabel())+'</span>':t('Repositorio privado · solo para Iria'))+'</p></section>'+
 '<section><details><summary>'+t('Copias del cuaderno')+'</summary>'+btn(t('Exportar cuaderno'),"ask('book')")+btn(t('Importar cuaderno'),"ask('read')")+btn(t('Recuperar copia anterior'),'restoreAll()')+'</details></section>'+
 '<section><details><summary>'+t('Ajustes')+' · GitHub</summary>'+account+'</details></section>'+
 '<section><details><summary>'+t("Cuaderno de Notas de Iria")+' · Android 2.1</summary>'+btn(t('Buscar actualizaciones'),'Iria.updates(true)')+'</details></section>'
}
function disconnect(){
 if(flight){toast(t('Sincronizando…'));return}
 paused=true;autoStatus='';Iria.forget()
}
function syncAll(){
 if(flight){toast(t('Sincronizando…'));return}
 
 if(Iria.remembered()){runSync('',false);return}
 box(t('Sincronizar todo'),'<p>'+t('Usa la misma contraseña en todos los dispositivos.')+'</p>'+field('Contraseña','pw','','password')+(!rev?field('Repite la contraseña','pw2','','password'):'')+check('Recordar y sincronizar automáticamente','remember',true),()=>{
 let pass=$('pw').value;
 if(pass.length<12||(!rev&&pass!==$('pw2').value)){toast(t('Revisar')+' · 12+');return false}
 runSync(pass,$('remember').checked);return false
 },'Continuar')
}
function runSync(password,remember,base=rev){
 closeBox();wait();Iria.sync(remember?'remember':'sync','',password,str(db),(dirty?'+':'-')+base)
}
function conflict(remote,sha){
 box(t('Cambios en ambos dispositivos'),'<p>'+t('Elige qué cuaderno completo conservar. No se mezclarán las notas.')+'</p>'+
 select([['',t('Seleccionar')],['remote','GitHub'],['local',t('Este móvil')]],'',''),()=>{
 let choice=$('overlay').querySelector('select').value;if(!choice)return false;
 if(choice==='remote'){replaceAll(remote,sha,true);toast(t('Sincronizado'));return}
 if(!confirm(t('Sustituir la copia de GitHub')+'?'))return false;
 if(!Iria.previous(str(remote))){toast(t('Error al guardar'));return false}
 if(Iria.remembered())runSync('',false,sha);
 else box(t('Sincronizar todo'),field('Contraseña','pw','','password'),()=>{runSync($('pw').value,false,sha);return false},'Continuar');
 return false
 })
}
function warn(){return !G().terms.some(b=>weight(b)>100)||confirm(t('Peso total')+' > 100 %. '+t('¿Continuar?'))}
function pdfName(course){return String(course||'').replace(/[\\/:*?"<>|\x00-\x1f]/g,'-').trim().replace(/[. ]+$/,'').replace(/\.pdf$/i,'').trim()||'Iria'}
function pdf(fin){closeBox();if(!warn())return;let b=B(),html='';for(let j=0;j<(fin?1:b.cols.length);j+=4){let cols=fin?['1','2','3']:b.cols.slice(j,j+4).map((c,k)=>c+' · '+b.weights[j+k]+' %');html+='<article><h2>'+esc(G().name)+' · '+(fin?t('Nota final'):(term+1)+' '+t('Eval.'))+'</h2><table><thead><tr><th>'+t('Alumno')+'</th>'+cols.map(c=>'<th>'+esc(c)+'</th>').join('')+'<th>Total</th></tr></thead><tbody>'+b.rows.map((r,i)=>{let a=G().terms.map(x=>score(x,i)),v=fin?(a.includes(null)?null:a.reduce((x,y)=>x+y)/3):a[term];return '<tr><td>'+esc(r[0])+'</td>'+(fin?a.map(fmt):r.slice(j+1,j+5)).map(x=>'<td>'+esc(x)+'</td>').join('')+'<td>'+fmt(v)+' '+rank(v)+'</td></tr>'}).join('')+'</tbody></table></article>'}
 $('report').innerHTML=html;Iria.print(pdfName(G().name))}
function file(op){closeBox();
 if(op==='group'||op==='readGroup'){
 let save=op==='group';if(save&&!warn())return;
 box(t(save?'Guardar copia':'Abrir copia'),'<p>'+t(save?'Usa al menos 12 caracteres.':'Introduce la contraseña de la copia.')+'</p>'+field('Contraseña','pw','','password')+(save?field('Repite la contraseña','pw2','','password'):''),()=>{
 let pass=$('pw').value;
 if(!pass||save&&(pass!==$('pw2').value||pass.length<12)){toast(t('Revisar')+(save?' · 12+':''));return false}
 Iria.file(op,save?str(G()):'',pass)
 },'Continuar');return
 }
 let {cols,weights,included,directTen}=B();Iria.file(op,str({format:'Iria-1',cols,weights,included,directTen}),'')
}
function wait(){busy=true;$('overlay').innerHTML='<div class="sheet"><div><h2>'+t('Procesando…')+'</h2></div></div>'}
function setupRepo(){
 box(t('Crear Cuaderno-Data'),'<p>'+t('Usa un token temporal con Repository creation (write). No se guardará.')+'</p>'+btn(t('Generar token'),'Iria.github(3)')+field('Token','createToken','','password')+btn(t('Crear desde el navegador'),'Iria.github(2)'),()=>{
 let token=$('createToken').value.trim();if(!token)return false;closeBox();wait();Iria.sync('create',token,'','','');return false
 },'Crear privado')
}
function ask(op){let connect=op==='connect',write=op==='book';
 box(connect?'GitHub · Cuaderno-Data':t(({read:'Importar cuaderno',book:'Exportar cuaderno'})[op]),(connect?'<p>'+t('Token para Cuaderno-Data con permiso de lectura y escritura de contenido.')+'</p>'+btn(t('Generar token'),'Iria.github(1)'):'<p>'+t(write?'Usa al menos 12 caracteres.':'Introduce la contraseña de la copia.')+'</p>')+field(connect?'Token':'Contraseña','pw','','password')+(write?field('Repite la contraseña','pw2','','password'):''),()=>{
 let pass=$('pw').value;
 if(!pass||write&&(pass!==$('pw2').value||pass.length<12)){toast(t('Revisar')+(write?' · 12+':''));return false}

 db.tab=term;
 if(op==='book'||op==='read')Iria.file(op,str(db),pass);
 else{closeBox();wait();Iria.sync(op,connect?pass:'',connect?'':pass,str(db),rev);return false}
 },'Continuar')}
function replaceAll(d,sha,automatic=false){if(flight){toast(t("Sincronizando…"));return}validate(d);if(!automatic&&!confirm(t('Reemplazar todo el cuaderno')+'?'))return;
 if(!Iria.previous(str(db)))throw Error();
 if(!Iria.save(str({db:d,rev:sha,dirty:!sha})))throw Error();db=d;rev=sha;dirty=!sha;sequence++;paused=!sha;autoStatus="";updateAlarms();past=[];future=[];term=db.tab<3?db.tab:0;go(automatic?3:db.tab===3?1:db.tab===4?2:0)}
function restoreAll(){try{replaceAll(JSON.parse(Iria.previous('')),'')}catch(e){toast(t('Sin copias'))}}
function restore(){closeBox();let list=db.items.filter(x=>x.day).sort((a,b)=>b.day.localeCompare(a.day));if(!list.length){toast(t('Sin copias'));return}
 box(t('Restaurar copia'),select(list.map((x,i)=>[i,x.day+' · '+x.data.name]),0,''),()=>addGroup(clone(list[$('overlay').querySelector('select').value].data)))}
function addGroup(data){let d=clone(db),x={id:uid(),day:'',data};d.items.push(x);validate(d);let n=data.name,i=2;while(active().some(y=>y.data.name===data.name))data.name=n+' '+i++;change(()=>{db.items.push(x);db.selected=x.id;page=0;term=0})}
function applyTemplate(m){if(m.format!=='Iria-1'||!m.cols.length||m.cols.length>1000||m.weights.length!==m.cols.length||m.included.length!==m.cols.length)throw Error();
 if(!confirm(t('Cargar plantilla')+' · '+t('Las notas de actividades que no coincidan se eliminarán.') ))return;
 change(()=>{mark();let b=B(),used=new Set(),map=m.cols.map(c=>{let i=b.cols.findIndex((a,k)=>a===c&&!used.has(k));used.add(i);return i});for(let k of ['rows','notes'])b[k]=b[k].map(r=>[r[0],...map.map(i=>i<0?'':r[i+1])]);for(let k of ['cols','weights','included','directTen'])b[k]=m[k];page=0})}
function receive(kind,data,sha){busy=false;closeBox();try{
 if(kind==='device'){
 box(t('Entrar con GitHub'),'<p>'+t('Introduce este código en GitHub y vuelve aquí.')+'</p><h1 id="deviceCode">'+esc(data)+'</h1>',()=>{Iria.github(4);return false},'Abrir GitHub');
 let el=$('deviceCode');function poll(){if(el.isConnected)Iria.devicePoll(data)}
 window.deviceRetry=ms=>setTimeout(poll,ms);deviceRetry(+sha);return}
 if(kind==='deviceError'){alert(t('Revisa la instalación en Cuaderno-Data y vuelve a entrar.'));deviceStart();return}
 if(kind==='cancel')return;
 if(kind==='missing'){
 box(data+'/Cuaderno-Data','<p>'+t('GitHub no muestra este repositorio. Si ya existe, revisa el acceso del token. ¿Quieres crearlo como privado?')+'</p>'+btn(t('Conectar'),"ask('connect')")+'<p>'+t('Usa un token temporal con Repository creation (write). No se guardará.')+'</p>'+btn(t('Generar token'),'Iria.github(3)')+field('Token','createToken','','password')+btn(t('Crear desde el navegador'),'Iria.github(2)'),()=>{
 let token=$('createToken').value.trim();if(!token)return false;closeBox();wait();Iria.sync('create',token,'','',data);return false
 },'Crear privado');return}
 if(kind==='created'){alert(data+'/Cuaderno-Data · '+t('Conecta ahora con un token solo para este repositorio.'));ask('connect');return}
 
 if(kind==='error'&&data==='creation'){alert(t('Revisa el permiso de creación y si ya existe Cuaderno-Data.'));ask('connect');return}
 if(kind==='error'){toast(t(({missingRemote:'No se encuentra la copia remota',key:'Contraseña o archivo incorrecto',conflict:'Hay cambios en GitHub. Exporta una copia local antes de descargar.',private:'El repositorio debe ser privado y propio.',empty:'Sin copias'})[data]||'Error')+(data.startsWith('HTTP')?' · '+data:''));return}
 if(kind==='read'){replaceAll(JSON.parse(data),sha);return}
 if(kind==='readGroup'){addGroup(JSON.parse(data));return}
 if(kind==='readTemplate'){applyTemplate(JSON.parse(data));return}
 if(kind==='download'){replaceAll(JSON.parse(data),sha,true);toast(t('Sincronizado'));return}
 if(kind==='conflict'){paused=true;updateLabel(t('Revisar cambios'));conflict(validate(JSON.parse(data)),sha);return}
 if(kind==='push'){rev=sha;dirty=false;paused=false;autoStatus='';persist();render();toast(t('Sincronizado'));return}if(kind==='connected'){rev='';paused=false;autoStatus='';persist();render();syncAll();return}
 render();toast(kind==='connected'?'GitHub · '+data:t('Hecho'))
 }catch(e){toast(t('Error'))}}
try{let raw=Iria.load();if(raw){let x=JSON.parse(raw);db=validate(x.db);rev=x.rev||'';dirty=x.dirty!==false;term=db.tab<3?db.tab:0}else{init();persist()}render();updateAlarms();if(typeof Iria.takeDay==='function')openReminder()}catch(e){$('app').textContent='Error · Iria';}


function updateNotice(state){
 if(state==='current')return toast(t('Ya está al día'));
 if(state==='error')return toast(t('No se pudo comprobar la actualización'));
 if(busy||submit||document.hidden||['INPUT','TEXTAREA'].includes(document.activeElement.tagName)){setTimeout(()=>updateNotice(state),5000);return}
 box(t('Actualización disponible'),'<p>'+t('Android pedirá permiso para instalar la nueva versión.')+'</p>',()=>Iria.installUpdate(),'Actualizar')
}
if(typeof Iria.updates==='function'){
 soon(1500);
 setInterval(()=>{if(!document.hidden&&!flight&&!editing())automatic(false)},60000);
 document.addEventListener('visibilitychange',()=>{if(document.hidden)leaveSync();else soon(750)});
 window.addEventListener('online',()=>soon(750))
}
if(typeof Iria.updates==='function')setTimeout(()=>Iria.updates(false),3200);

function capture(){closeBox();Iria.captureOnce();toast(t('Capturas activadas durante 1 minuto'))}

function leaveSync(){
 if(document.activeElement&&document.activeElement.matches('input[inputmode=decimal]'))document.activeElement.blur();
 automatic(true)
}

function deviceStart(){
 box(t('Activar sincronización'),'<p>'+t('Solo la primera vez en tu cuenta. Crea Cuaderno-Data como privado si aún no existe. Después instala la aplicación solo en Cuaderno-Data.')+'</p>'+btn('1 · '+t('Crear Cuaderno-Data'),'Iria.github(2)')+btn('2 · '+t('Instalar en GitHub'),'Iria.github(5)'),()=>{closeBox();wait();Iria.deviceStart();return false},'Entrar con GitHub')
}
