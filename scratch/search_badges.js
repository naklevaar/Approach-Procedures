const fs = require('fs');
const readline = require('readline');

async function searchBadges() {
    // Check if any of these GUIDs or names appear in MainScene.unity
    const badgeFiles = [
        '5.2 % OPTIMUM.png.meta',
        '6.5 % MAX.png.meta',
        'COMMON THERESHOLD.png.meta',
        'FAF REFERENCE.png.meta'
    ];

    const guids = {};
    for (const bf of badgeFiles) {
        const content = fs.readFileSync('Assets/Project Files/Art/Scene_12_images/' + bf, 'utf-8');
        const m = content.match(/guid: ([0-9a-f]+)/);
        if (m) guids[m[1]] = bf;
    }
    console.log('Badge GUIDs:', guids);

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let lineNum = 0;
    for await (const line of rl) {
        lineNum++;
        for (const g in guids) {
            if (line.includes(g)) {
                console.log(`Line ${lineNum} references ${guids[g]}`);
            }
        }
    }
    console.log('Search finished.');
}

searchBadges();
