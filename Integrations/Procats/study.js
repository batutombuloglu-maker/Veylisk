// Loaded inside the signed-in study workspace. Never send account identifiers,
// raw records, descriptions, other days or the user's saved study history.
export function todayQueue(days, tasks, date) {
  const ids=new Set(days.filter(d=>d.date===date).map(d=>d.id));
  let done=0, missed=0, total=0, position=0, next=null;
  for(const t of tasks) {
    if(!ids.has(t.dayId))continue;
    total++;
    if(t.completed)done++;
    else if(t.missed)missed++;
    else if(!next){next=t;position=total;}
  }
  return {total,done,missed,position,next};
}

export function taskEdit(t,op,minutes,questions,date) {
  if(!t||t.completed||t.missed||!['save','done','miss'].includes(op)||
      !Number.isInteger(minutes)||minutes<0||minutes>1440||
      !Number.isInteger(questions)||questions<0||questions>100000)return null;
  const out={...t,studyMinutes:minutes,studyQuestions:questions};
  if(op!=='save'){
    out.completed=op==='done';out.missed=!out.completed;
    out.completedDate=out.completed?date:null;
    out.activityDate=out.completed&&!t.isExempt?date:null;
  }
  return out;
}

export function attachStudy(reports,refresh) {
  if(!window.procatsDesktop?.onStudy)return;
  const api=window.procatsDesktop;
  const session=crypto.randomUUID();
  let last='',sequence=0,lastSent=0,poll,busy=false;
  let dirty=true,blocked=true;
  window.addEventListener('procats-sync-status',()=>{dirty=true;});
  function locked(){return document.body.classList.contains('auth-locked');}
  function read(){
    const date=localDate(), queue=todayQueue(days,tasks,date), t=queue.next;
    const cycle=window.ProcatsCycle?.snapshot()?.cycle;
    const s=window.ProcatsTimerState(), subject=reports.selected()?.subject||'';
    if(dirty){
      const {conflict,status}=ProcatsSync.getState();
      blocked=conflict||['storage','signin','conflict'].includes(status);
      dirty=false;
    }
    const model={
      date,subject:subject.slice(0,50),phase:s.phase||'timer',round:s.round||0,rounds:cycle?.rounds||0,
      running:!!s.running,seconds:s.running?0:s.remaining,ends:s.running?s.endTime:0,
      watch:swRunning,watchStart:swRunning?swStartTime:0,saved:swSavedTime,
      total:queue.total,done:queue.done,missed:queue.missed,position:queue.position,
      title:(t?.title||'').slice(0,160),minutes:t?.studyMinutes||0,questions:t?.studyQuestions||0,
      blocked:!!(blocked||dataImportPending)
    };
    const signature=JSON.stringify([model,t?.id,t?.title,t?.dayId,t?.isExempt,cycle?.id]);
    if(signature!==last){last=signature;sequence++;}
    model.rev=session+'-'+sequence;
    return {model,t};
  }
  function send(ack='',error=''){
    if(locked()){api.studyState({locked:true});lastSent=0;return;}
    const before=sequence;
    const {model}=read();
    if(!ack&&before===sequence&&Date.now()-lastSent<12000)return;
    lastSent=Date.now();
    api.studyState({...model,ack,error});
  }
  async function action(command){
    if(locked())return 'sync';
    dirty=true;
    const {model:m,t}=read();
    if(command.rev!==m.rev)return 'changed';
    if(m.blocked)return 'sync';
    const op=command.op;
    if(['save','done','miss'].includes(op)){
      const updated=taskEdit(t,op,command.minutes,command.questions,m.date);
      if(!updated)return 'changed';
      // Commit status, activity date and absolute totals as a single native edit.
      const list=tasks.map(item=>item===t?updated:item);
      if(!commitAppSections({yks_v3_tasks:list}))return 'sync';
      tasks=list;renderDays();renderTasks();refreshActivity();refresh();
    }else if(op==='pause'&&m.running)pauseTimer();
    else if(op==='start'&&!m.running&&m.seconds>0)startTimer();
    else if(op==='reset'&&(m.running||m.seconds>0))resetTimer();
    else if((op==='five'||op==='twentyFive')&&!m.running&&!m.seconds&&m.phase==='timer'){
      setTimer(op==='five'?5:25);startTimer();
    }else if((op==='watchStart'&&!swRunning)||(op==='watchPause'&&swRunning))swToggle();
    else if(op==='watchReset'&&!swRunning)swReset();
    else return 'changed';
    await ProcatsSync.flush();
    const state=ProcatsSync.getState();
    return state.localSaved&&!state.conflict?'':'sync';
  }
  api.onStudy(async command=>{
    if(command.op==='disconnect'){clearInterval(poll);poll=null;return;}
    if(command.op==='connect'){
      clearInterval(poll);lastSent=0;
      poll=setInterval(()=>{if(!busy)send();},950);
      send();return;
    }
    if(busy||!command.id)return;
    busy=true;
    try{send(command.id,await action(command));}
    catch{send(command.id,'sync');}
    finally{busy=false;}
  });
  new MutationObserver(()=>{if(poll&&locked())send();}).observe(document.body,{attributes:true,attributeFilter:['class']});
  window.addEventListener('pagehide' ,()=>clearInterval(poll),{once:true});
}
