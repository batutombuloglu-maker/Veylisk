// Apply only to a staged copy of the Procats Windows project with www prepared.
const fs=require('node:fs'), path=require('node:path');
const root=path.resolve(process.argv[2]||'.');
const file=name=>path.join(root,name);
const manifest=JSON.parse(fs.readFileSync(file('package.json'),'utf8'));
if(manifest.name!=='procats-windows'||manifest.version!=='2.2.9'||manifest.build.files.includes('link.cjs'))
  throw Error('Expected an unmodified Procats 2.2.9 Windows build tree');
const edits=[];
function patch(name,mark,addition){
  const source=fs.readFileSync(file(name),'utf8');
  if(source.split(mark).length!==2)throw Error('Unexpected '+name);
  edits.push([name,source.replace(mark,()=>mark+addition)]);
}
patch('main.cjs',"let mainWindow;","\nrequire('./link.cjs')({ipcMain,validSender});");
patch('preload.cjs','bundledAssets: true,',[
  '',
  '  onStudy(fn){',
  '    if(typeof fn!=="function")return;',
  '    ipcRenderer.on("study:request",(_event,command)=>fn(command));',
  '    ipcRenderer.send("study:ready");',
  '  },',
  '  studyState: snapshot=>ipcRenderer.send("study:state",snapshot),'
].join('\n'));
manifest.build.files.push('link.cjs');
for(const [name,source] of edits)fs.writeFileSync(file(name),source);
fs.copyFileSync(path.join(__dirname,'link.cjs'),file('link.cjs'));
fs.writeFileSync(file('package.json'),JSON.stringify(manifest,null,2)+'\n');
