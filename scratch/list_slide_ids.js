const fs = require('fs');
const path = require('path');

const dir = 'Assets/Project Files/Scripts/ScriptableObjects/Scripts';
const files = fs.readdirSync(dir).filter(f => f.endsWith('.asset'));

for (const f of files) {
    const content = fs.readFileSync(path.join(dir, f), 'utf-8');
    const m = content.match(/slideId:\s*(.*)/);
    console.log(`${f.padEnd(20)} -> slideId: ${m ? m[1] : 'NONE'}`);
}
