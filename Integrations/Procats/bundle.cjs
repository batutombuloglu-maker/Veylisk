// Use the Procats project's own bundler and unmodified web sources.
const path=require('path'), fs=require('fs');
const project=path.resolve(process.argv[2]);
const out=path.resolve(process.argv[3],'www');
const {build}=require(path.join(project,'node_modules/esbuild-wasm'));
if(require(path.join(project,'package.json')).version!=='2.2.9')throw Error('Expected 2.2.9');
build({
  entryPoints:[path.join(project,'public/firebase-client.js')],
  outfile:path.join(out,'firebase-client.js'),
  bundle:true,format:'esm',platform:'browser',target:['chrome120','safari17'],minify:true,legalComments:'linked',
  plugins:[{name:'windows-study',setup(builder){
    builder.onLoad({filter:/[\\/]study[\\/]hub\.js$/},({path:source})=>{
      const hub=fs.readFileSync(source,'utf8');
      if(hub.split('setupCycle(reports);').length!==2)throw Error('Unexpected study entry point');
      return {contents:"import {attachStudy} from 'veylisk-study';\n"+
          hub.replace('setupCycle(reports);','setupCycle(reports);attachStudy(reports,refresh);'),
          loader:'js',resolveDir:path.dirname(source)};
    });
    builder.onResolve({filter:/^veylisk-study$/},()=>({path:path.join(__dirname,'study.js')}));
  }}]
}).catch(e=>{console.error(e);process.exitCode=1;});
