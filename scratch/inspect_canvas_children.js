const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find Canvas RectTransform 1965743761
const idx = sceneContent.indexOf('&1965743761\n');
const block = sceneContent.substring(idx, idx + 2500);

const childRegex = /- {fileID: (\d+)}/g;
let m;
const children = [];
// Find the m_Children section
const childrenSec = block.match(/m_Children:([\s\S]*?)m_Father:/);
if (childrenSec) {
    while ((m = childRegex.exec(childrenSec[1])) !== null) {
        children.push(m[1]);
    }
}

console.log(`Canvas has ${children.length} children.`);

for (const childRectId of children) {
    const cIdx = sceneContent.indexOf(`&${childRectId}\n`);
    if (cIdx === -1) continue;
    const cBlock = sceneContent.substring(cIdx, cIdx + 500);
    const goMatch = cBlock.match(/m_GameObject: {fileID: (\d+)}/);
    if (!goMatch) continue;
    const goId = goMatch[1];
    
    const goIdx = sceneContent.indexOf(`&${goId}\n`);
    if (goIdx === -1) continue;
    const goBlock = sceneContent.substring(goIdx, goIdx + 400);
    const nameMatch = goBlock.match(/m_Name: (.*)/);
    const activeMatch = goBlock.match(/m_IsActive: (\d+)/);
    
    console.log(`Child Rect ${childRectId.padEnd(12)} -> GO ${goId.padEnd(12)} | Active: ${activeMatch ? activeMatch[1] : '?'} | Name: ${nameMatch ? nameMatch[1] : '?'}`);
}
