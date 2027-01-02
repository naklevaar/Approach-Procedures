const fs = require('fs');

const seqContent = fs.readFileSync('Assets/Project Files/Scripts/ScriptableObjects/TutorialSequence.asset', 'utf-8');
const guids = [...seqContent.matchAll(/guid: ([0-9a-f]+)/g)].map(m => m[1]);

// Map GUID to filename
const metaFiles = [];
function scanMetas(dir) {
    const files = fs.readdirSync(dir, { withFileTypes: true });
    for (const f of files) {
        const full = dir + '/' + f.name;
        if (f.isDirectory()) scanMetas(full);
        else if (f.name.endsWith('.meta')) {
            const c = fs.readFileSync(full, 'utf-8');
            const m = c.match(/guid: ([0-9a-f]+)/);
            if (m) metaFiles.push({ guid: m[1], path: full.replace('.meta', '') });
        }
    }
}
scanMetas('Assets');

const map = new Map(metaFiles.map(m => [m.guid, m.path]));
console.log('SequenceData Slides:');
guids.forEach((g, idx) => {
    console.log(`${idx}: ${g} -> ${map.get(g) || 'UNKNOWN'}`);
});
