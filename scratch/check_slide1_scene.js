const fs = require('fs');
const readline = require('readline');

const rl = readline.createInterface({
    input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
    crlfDelay: Infinity
});

let lineNum = 0;
let lastGoId = null;

const targets = [
    'minimum decision', 'top_view', 'side_view', 'precision', 'apv',
    'non_precision', 'non-precision', 'drag', 'drop', 'example', '1st page'
];

rl.on('line', (line) => {
    lineNum++;
    if (line.startsWith('--- !u!1 &')) {
        lastGoId = line.substring(10).trim();
    }
    if (line.startsWith('  m_Name: ')) {
        const name = line.substring(10).trim();
        const lower = name.toLowerCase();
        for (const t of targets) {
            if (lower.includes(t)) {
                console.log(`Line ${lineNum}: GO ID ${lastGoId}, Name: "${name}"`);
                break;
            }
        }
    }
});

rl.on('close', () => {
    console.log('Done scanning.');
});
