const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const btnIds = ['2121708479', '510725725', '777618965', '241751769'];

for (const id of btnIds) {
    const idx = sceneContent.indexOf(`&${id}\n`);
    if (idx !== -1) {
        const block = sceneContent.substring(idx, idx + 800);
        // Find text component among children
        const childMatch = block.match(/m_Children:\s*\n\s*- {fileID: (\d+)}/);
        if (childMatch) {
            const childIdx = sceneContent.indexOf(`&${childMatch[1]}\n`);
            if (childIdx !== -1) {
                const childBlock = sceneContent.substring(childIdx, childIdx + 600);
                const goMatch = childBlock.match(/m_GameObject: {fileID: (\d+)}/);
                if (goMatch) {
                    const goIdx = sceneContent.indexOf(`&${goMatch[1]}\n`);
                    const goBlock = sceneContent.substring(goIdx, goIdx + 600);
                    const textMatch = goBlock.match(/m_text: (.*)/) || sceneContent.substring(goIdx, goIdx + 1200).match(/m_text: (.*)/);
                    console.log(`Btn GO &${id} child GO &${goMatch[1]} text: ${textMatch ? textMatch[1] : 'none'}`);
                }
            }
        }
    }
}
