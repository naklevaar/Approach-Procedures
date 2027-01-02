const fs = require('fs');
const readline = require('readline');

const rl = readline.createInterface({
    input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
    crlfDelay: Infinity
});

let lineNum = 0;
let lastGoId = null;

rl.on('line', (line) => {
    lineNum++;
    if (line.startsWith('--- !u!1 &')) {
        lastGoId = line.substring(10).trim();
    }
    if (line.startsWith('  m_Name: ') && line.toLowerCase().includes('skip')) {
        console.log(`Line ${lineNum}: GO ID ${lastGoId}, ${line.trim()}`);
    }
});

rl.on('close', () => {
    console.log("Scan finished.");
});
