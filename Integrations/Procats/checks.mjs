import test from 'node:test';
import assert from 'node:assert/strict';
import {todayQueue,taskEdit} from './study.js';
const date='2026-12-30',days=[{id:1,date},{id:2,date:'2026-12-31'}];
test('today only, in plan order, skip both done and missed',()=>{
  const tasks=[{dayId:2},...Array.from({length:5},(_,i)=>({dayId:1,completed:i<3}))];
  const q=todayQueue(days,tasks,date);
  assert.deepEqual([q.done,q.total,q.position],[3,5,4]);
  tasks[4]=taskEdit(q.next,'done',32,15,date);
  assert.equal(todayQueue(days,tasks,date).position,5);
  tasks[5]=taskEdit(tasks[5],'miss',10,7,date);
  assert.deepEqual(todayQueue(days,tasks,date),{done:4,total:5,position:0,next:null,missed:1});
  assert.equal(tasks[4].activityDate,date);
  assert.equal(tasks[5].activityDate,null);
});
test('absolute totals, bounds, exemptions and replay',()=>{
  const t=taskEdit({isExempt:true},'save',32,15,date);
  assert.deepEqual(taskEdit(t,'save',32,15,date),t);
  for(const [m,q] of [[-1,1],[1.5,1],[1441,0],[1,100001],[0,-1]])
    assert.equal(taskEdit(t,'done',m,q,date),null);
  const result=taskEdit(t,'done',1440,100000,date);
  assert.equal(result.activityDate,null);
  assert.equal(taskEdit(result,'done',0,0,date),null);
});
