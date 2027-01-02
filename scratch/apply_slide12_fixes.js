const fs = require('fs');
const readline = require('readline');

async function applySlide12Fixes() {
    console.log('1. Backing up files to scratch/...');
    fs.copyFileSync('Assets/Scenes/MainScene.unity', 'scratch/MainScene.unity.bak');
    fs.copyFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_12.asset', 'scratch/Scene_12.asset.bak');
    console.log('Backups created successfully.');

    // 2. Update Scene_12.asset
    let scene12 = fs.readFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_12.asset', 'utf-8');
    scene12 = scene12.replace('slideId: Scene_12', 'slideId: Slide_012');
    scene12 = scene12.replace(
        'instructionText: Click each button to view its image.',
        'instructionText: Select each button to examine the Header / Briefing, Plan View, and Profile View of the ICAO Approach Chart.'
    );
    fs.writeFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_12.asset', scene12, 'utf-8');
    console.log('Scene_12.asset updated successfully.');

    // 3. Update MainScene.unity stream-based to avoid memory spikes
    console.log('3. Updating MainScene.unity...');
    const src = 'Assets/Scenes/MainScene.unity';
    const tmpDst = 'Assets/Scenes/MainScene.unity.tmp';

    const rl = readline.createInterface({
        input: fs.createReadStream(src),
        crlfDelay: Infinity
    });
    const outStream = fs.createWriteStream(tmpDst);

    let currentBlockHeader = '';
    let currentId = '';
    let currentBlock = [];

    function processBlock(id, header, lines) {
        if (id === '1278232429') { // GameObject Scene 12
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_Name: Scene 12')) {
                    lines[i] = '  m_Name: Scene 12 Buttons';
                    console.log('Updated 1278232429 m_Name -> Scene 12 Buttons');
                }
            }
        } else if (id === '781041022') { // Button 12_1 TMP
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_text: ICAO')) {
                    lines[i] = '  m_text: Header / Briefing';
                    console.log('Updated 781041022 m_text -> Header / Briefing');
                }
                if (lines[i].includes('m_enableAutoSizing: 0')) {
                    lines[i] = '  m_enableAutoSizing: 1';
                }
                if (lines[i].includes('m_fontSizeMax: 72')) {
                    lines[i] = '  m_fontSizeMax: 36';
                }
            }
        } else if (id === '1251104348') { // Button 12_2 TMP
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_text:')) {
                    lines[i] = '  m_text: Plan View';
                    console.log('Updated 1251104348 m_text -> Plan View');
                }
                if (lines[i].includes('m_enableAutoSizing: 0')) {
                    lines[i] = '  m_enableAutoSizing: 1';
                }
                if (lines[i].includes('m_fontSizeMax: 72')) {
                    lines[i] = '  m_fontSizeMax: 36';
                }
            }
        } else if (id === '488151894') { // Button 12_3 TMP
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_text: Base Turn')) {
                    lines[i] = '  m_text: Profile View';
                    console.log('Updated 488151894 m_text -> Profile View');
                }
                if (lines[i].includes('m_enableAutoSizing: 0')) {
                    lines[i] = '  m_enableAutoSizing: 1';
                }
                if (lines[i].includes('m_fontSizeMax: 72')) {
                    lines[i] = '  m_fontSizeMax: 36';
                }
            }
        }
        outStream.write(lines.join('\n') + '\n');
    }

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.length > 0) {
                processBlock(currentId, currentBlockHeader, currentBlock);
            }
            currentBlockHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (currentBlock.length > 0) {
        processBlock(currentId, currentBlockHeader, currentBlock);
    }
    outStream.end();

    await new Promise(resolve => outStream.on('finish', resolve));

    // Replace MainScene.unity with tmpDst
    fs.unlinkSync(src);
    fs.renameSync(tmpDst, src);
    console.log('MainScene.unity updated and replaced successfully.');
}

applySlide12Fixes().catch(err => {
    console.error('Error applying fixes:', err);
    process.exit(1);
});
