'use strict';
// Only the installed Windows client participates. No network listener.
module.exports=function install({ipcMain,validSender}) {
  const fs=require('node:fs/promises'),net=require('node:net'),path=require('node:path');
  const descriptor=path.join(process.env.LOCALAPPDATA,'LiquidIsland','study-link');
  let owner=null,client=null,epoch=0,retry;
  function close(){
    epoch++;clearTimeout(retry);
    if(client)client.destroy();
    client=null;owner=null;
  }
  async function open(ticket){
    if(ticket!==epoch||!owner||owner.isDestroyed())return;
    const later=()=>{if(ticket===epoch)retry=setTimeout(()=>open(ticket),4000);};
    let id;
    try{
      const file=await fs.lstat(descriptor);
      if(!file.isFile()||file.size!==32)return later();
      id=await fs.readFile(descriptor,'ascii');
      if(!/^[0-9a-f]{32}$/.test(id))return later();
    }catch{return later();}
    if(ticket!==epoch||!owner||owner.isDestroyed())return;
    let data='';
    const socket=client=net.createConnection('\\\\.\\pipe\\Veylisk-'+id);
    socket.setEncoding('utf8');
    socket.on('error',()=>socket.destroy());
    socket.on('close',()=>{
      if(socket!==client)return;
      client=null;
      if(owner&&!owner.isDestroyed())owner.send('study:request',{op:'disconnect'});
      later();
    });
    socket.on('data',part=>{
      if(socket!==client||!owner||owner.isDestroyed())return;
      data+=part;
      if(data.length>8192)return socket.destroy();
      let at;
      while((at=data.indexOf('\n'))>=0){
        let c;
        try{c=JSON.parse(data.slice(0,at));}catch{return socket.destroy();}
        data=data.slice(at+1);
        if(!c||!['connect','save','done','miss','pause','start','reset','five','twentyFive',
            'watchStart','watchPause','watchReset'].includes(c.op))return socket.destroy();
        if(c.op!=='connect'&&(!/^[0-9a-f]{32}$/.test(c.id)||typeof c.rev!=='string'||c.rev.length>80))return socket.destroy();
        owner.send('study:request',{op:c.op,id:c.id,rev:c.rev,minutes:c.minutes,questions:c.questions});
      }
    });
  }
  ipcMain.on('study:ready',event=>{
    if(!validSender(event)||event.sender===owner)return;
    close();owner=event.sender;
    const ticket=epoch;
    owner.on('did-start-navigation',function leaving(_event,info,inPlace,main){
      const top=typeof info==='object'?info.isMainFrame&&!info.isSameDocument:main&&!inPlace;
      if(!top)return;
      this.removeListener('did-start-navigation',leaving);
      if(ticket===epoch)close();
    });
    owner.once('destroyed',()=>{if(ticket===epoch)close();});
    void open(ticket);
  });
  ipcMain.on('study:state',(event,state)=>{
    if(!client||!client.writable||owner!==event.sender||!validSender(event))return;
    try{
      if(state?.locked){client.destroy();return;}
      const line=JSON.stringify(state);
      if(line.length<=4096&&client.writableLength<16384)client.write(line+'\n');
    }catch{client.destroy();}
  });
};
