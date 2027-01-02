const fs = require('fs');
const readline = require('readline');

async function applySlide13Fixes() {
    console.log('1. Backing up Scene_13.asset and MainScene.unity...');
    fs.copyFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_13.asset', 'scratch/Scene_13.asset.bak');
    fs.copyFileSync('Assets/Scenes/MainScene.unity', 'scratch/MainScene.unity.s13.bak');
    console.log('Backups created successfully.');

    // 2. Update Scene_13.asset
    let scene13 = fs.readFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_13.asset', 'utf-8');
    scene13 = scene13.replace('slideId: Slide_009', 'slideId: Slide_013');
    scene13 = scene13.replace(
        'previousSlide: {fileID: 11400000, guid: 21e150bb0c5392049ac3445337ad593e, type: 2}',
        'previousSlide: {fileID: 11400000, guid: ed089aadc07b84641af5c22b698088bf, type: 2}'
    );
    scene13 = scene13.replace(
        'instructionText: Press the button to plot the RNAV waypoint and flight path.',
        'instructionText: Select \'Plot RNAV Path\' to calculate the waypoint fix from ground VORs and view the Area Navigation approach route.'
    );
    fs.writeFileSync('Assets/Project Files/Scripts/ScriptableObjects/Scripts/Scene_13.asset', scene13, 'utf-8');
    console.log('Scene_13.asset updated successfully.');

    // 3. Update MainScene.unity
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
        if (id === '1578540085') { // Middle_point Transform
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_LocalPosition:')) {
                    lines[i] = '  m_LocalPosition: {x: 750, y: 913.5002, z: -2594.1997}';
                    console.log('Updated 1578540085 Middle_point m_LocalPosition -> x: 750');
                }
            }
        } else if (id === '1878920488') { // Button TMP text
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('m_text: Click to start')) {
                    lines[i] = '  m_text: Plot RNAV Path';
                    console.log('Updated 1878920488 m_text -> Plot RNAV Path');
                }
                if (lines[i].includes('m_enableAutoSizing: 0')) {
                    lines[i] = '  m_enableAutoSizing: 1';
                }
            }
        } else if (id === '2012736938') { // PrefabInstance of Low Poly Filler Flight_13
            let inRotW = false, inRotX = false, inRotY = false, inRotZ = false, inEulerY = false;
            for (let i = 0; i < lines.length; i++) {
                if (lines[i].includes('propertyPath: m_LocalRotation.w')) inRotW = true;
                else if (inRotW && lines[i].includes('value:')) {
                    lines[i] = '      value: 0.705135';
                    inRotW = false;
                }

                if (lines[i].includes('propertyPath: m_LocalRotation.x')) inRotX = true;
                else if (inRotX && lines[i].includes('value:')) {
                    lines[i] = '      value: -0.705135';
                    inRotX = false;
                }

                if (lines[i].includes('propertyPath: m_LocalRotation.y')) inRotY = true;
                else if (inRotY && lines[i].includes('value:')) {
                    lines[i] = '      value: 0.052772';
                    inRotY = false;
                }

                if (lines[i].includes('propertyPath: m_LocalRotation.z')) inRotZ = true;
                else if (inRotZ && lines[i].includes('value:')) {
                    lines[i] = '      value: 0.052772';
                    inRotZ = false;
                }

                if (lines[i].includes('propertyPath: m_LocalEulerAnglesHint.y')) inEulerY = true;
                else if (inEulerY && lines[i].includes('value:')) {
                    lines[i] = '      value: 8.56';
                    inEulerY = false;
                    console.log('Updated 2012736938 Low Poly Filler Flight_13 heading -> 8.56 deg');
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

    fs.unlinkSync(src);
    fs.renameSync(tmpDst, src);
    console.log('MainScene.unity updated successfully.');
}

applySlide13Fixes().catch(err => {
    console.error('Error applying fixes:', err);
    process.exit(1);
});
