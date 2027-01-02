const fs = require('fs');
const readline = require('readline');

async function inspectAllNextBtnComps() {
    // 7375586283781056519 (NextBtn)
    // 5807910931710808668 (Right)
    const targets = new Set([
        '7375586283781056519', '3900570868354429309', '4315327354649607110', '6292697683092639565', '2184991664675498656', '7375586283781056520',
        '5807910931710808668', '1994114106476040970', '1305642212125191153', '4380272467394756473', '8237299967548668933'
    ]);

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const saved = new Map();

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (targets.has(currentId)) {
                saved.set(currentId, currentBlock.join('\n'));
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (targets.has(currentId)) {
        saved.set(currentId, currentBlock.join('\n'));
    }

    for (const [id, text] of saved.entries()) {
        console.log(`\n=== ID ${id} ===\n`, text);
    }
}

inspectAllNextBtnComps();
