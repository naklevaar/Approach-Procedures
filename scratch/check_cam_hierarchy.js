const fs = require('fs');
const content = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Trace GO 330585543
function getTransformOfGo(goId) {
    const m = content.match(new RegExp(`--- !u!4 &(\\d+)[\\s\\S]*?m_GameObject: {fileID: ${goId}}`));
    return m ? m[1] : null;
}

let curGo = '330585543';
while (curGo) {
    const trMatch = content.match(new RegExp(`--- !u!4 &(\\d+)[\\s\\S]*?m_GameObject: {fileID: ${curGo}}`));
    if (!trMatch) break;
    const trChunk = trMatch[0];
    const fatherMatch = trChunk.match(/m_Father: {fileID: (\d+)}/);
    const posMatch = trChunk.match(/m_LocalPosition: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}/);
    const rotMatch = trChunk.match(/m_LocalEulerAnglesHint: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}/);
    const nameMatch = content.match(new RegExp(`--- !u!1 &${curGo}[\\s\\S]*?m_Name: ([^\\n]+)`));
    
    console.log(`GO "${nameMatch ? nameMatch[1] : 'unknown'}" (${curGo}): pos=(${posMatch?.[1]}, ${posMatch?.[2]}, ${posMatch?.[3]}), rot=(${rotMatch?.[1]}, ${rotMatch?.[2]}, ${rotMatch?.[3]})`);
    
    if (fatherMatch && fatherMatch[1] !== '0') {
        const fatherTrId = fatherMatch[1];
        const fGoMatch = content.match(new RegExp(`--- !u!4 &${fatherTrId}[\\s\\S]*?m_GameObject: {fileID: (\\d+)}`));
        curGo = fGoMatch ? fGoMatch[1] : null;
    } else {
        curGo = null;
    }
}
