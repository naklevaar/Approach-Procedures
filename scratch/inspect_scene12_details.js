const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf-8');

function findObjectBlocks(content, name) {
    const blocks = [];
    const regex = new RegExp(`--- !u!1 &(\\d+)[\\s\\S]*?m_Name: ${name}\\r?\\n`, 'g');
    let m;
    while ((m = regex.exec(content)) !== null) {
        blocks.push(m[1]);
    }
    return blocks;
}

console.log('Scene 12 GameObjects:', findObjectBlocks(sceneContent, 'Scene 12'));
console.log('Scene 12 Buttons GameObjects:', findObjectBlocks(sceneContent, 'Scene 12 Buttons'));
console.log('Scene_12_Images GameObjects:', findObjectBlocks(sceneContent, 'Scene_12_Images'));

// Let's inspect the hierarchy under Scene 12
// Find GameObject 1278232429 and its children
const s12Match = sceneContent.match(/--- !u!1 &1278232429[\s\S]*?(?=--- !u!|\Z)/);
if (s12Match) {
    console.log('Found 1278232429:\n', s12Match[0].substring(0, 500));
}

// Find RectTransform of 1278232429
const rtMatch = sceneContent.match(new RegExp(`--- !u!224 &(\\d+)[\\s\\S]*?m_GameObject: {fileID: 1278232429}[\\s\\S]*?m_Children:([\\s\\S]*?)m_Father:`, 'm'));
if (rtMatch) {
    console.log('RectTransform children:\n', rtMatch[2]);
    // Find each child GameObject
    const childIds = [...rtMatch[2].matchAll(/fileID: (\d+)/g)].map(m => m[1]);
    console.log('Child transform IDs:', childIds);
    for (const cId of childIds) {
        // Find transform block
        const tBlock = sceneContent.match(new RegExp(`--- !u!(?:4|224) &${cId}[\\s\\S]*?m_GameObject: {fileID: (\\d+)}`));
        if (tBlock) {
            const goId = tBlock[1];
            const goBlock = sceneContent.match(new RegExp(`--- !u!1 &${goId}[\\s\\S]*?m_Name: (.*?)\\r?\\n`));
            console.log(`Child Transform ${cId} -> GameObject ${goId} Name: ${goBlock ? goBlock[1] : 'unknown'}`);
        }
    }
}
