const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function traceFather(rectId) {
    const idx = sceneContent.indexOf(`&${rectId}\n`);
    if (idx === -1) {
        console.log(`Not found: ${rectId}`);
        return;
    }
    const block = sceneContent.substring(idx, idx + 800);
    const goMatch = block.match(/m_GameObject: {fileID: (\d+)}/);
    const fatherMatch = block.match(/m_Father: {fileID: (\d+)}/);
    let goName = 'Unknown';
    if (goMatch) {
        const goIdx = sceneContent.indexOf(`&${goMatch[1]}\n`);
        if (goIdx !== -1) {
            const goBlock = sceneContent.substring(goIdx, goIdx + 500);
            const nameMatch = goBlock.match(/m_Name: (.*)/);
            if (nameMatch) goName = nameMatch[1];
        }
    }
    console.log(`Rect: ${rectId} -> GO: ${goMatch ? goMatch[1] : 'none'} ("${goName}") -> Father: ${fatherMatch ? fatherMatch[1] : 'none'}`);
    if (fatherMatch && fatherMatch[1] !== '0') {
        traceFather(fatherMatch[1]);
    }
}

traceFather('3900570868354429309'); // NextBtn RectTransform
