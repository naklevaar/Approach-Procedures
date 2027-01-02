const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const btnIds = ['2121708481', '510725727', '777618967', '241751771'];

for (const id of btnIds) {
    const idx = sceneContent.indexOf(`&${id}\n`);
    if (idx !== -1) {
        const block = sceneContent.substring(idx, idx + 600);
        const goMatch = block.match(/m_GameObject: {fileID: (\d+)}/);
        let goName = 'Unknown';
        if (goMatch) {
            const goIdx = sceneContent.indexOf(`&${goMatch[1]}\n`);
            if (goIdx !== -1) {
                const goBlock = sceneContent.substring(goIdx, goIdx + 400);
                const nameMatch = goBlock.match(/m_Name: (.*)/);
                if (nameMatch) goName = nameMatch[1];
            }
        }
        console.log(`Button &${id} -> GO ${goMatch ? goMatch[1] : 'none'} ("${goName}")`);
    } else {
        console.log(`Button &${id} not found`);
    }
}
