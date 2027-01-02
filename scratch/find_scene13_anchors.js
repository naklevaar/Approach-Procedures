const fs = require('fs');
const readline = require('readline');

async function findScene13Anchors() {
    const targets = [
        'Sphere_1', 'Sphere_2', 'Middle_point', 'Aircraft_start_point', 'End_point',
        'LeftVOR_Line', 'RightVOR_Line', 'Aircraft_RNAV_Path', 'RVR_Trigger_2',
        'Low Poly Filler Flight_13', 'Main_Cockpit_2', 'VOR_Scene13_1', 'VOR_Scene13_2'
    ];

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const tutObjects = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.length > 0) {
                const text = currentBlock.join('\n');
                for (const t of targets) {
                    if (text.includes(`objectId: ${t}`) || text.includes(`m_Name: ${t}`)) {
                        tutObjects.push({ id: currentId, header: currentHeader, lines: currentBlock });
                        break;
                    }
                }
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }

    console.log('Found', tutObjects.length, 'matching objects');
    for (const obj of tutObjects) {
        console.log(`\n=== ID ${obj.id} (${obj.header.trim()}) ===`);
        for (const l of obj.lines) {
            if (l.includes('m_Name:') || l.includes('objectId:') || l.includes('m_LocalPosition:') || l.includes('m_text:')) {
                console.log('   ' + l.trim());
            }
        }
    }
}

findScene13Anchors();
