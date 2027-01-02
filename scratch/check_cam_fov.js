const fs = require('fs');
const content = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find Main Camera
const camRegex = /--- !u!20 &(\d+)[\s\S]*?m_GameObject: \{fileID: 330585543\}[\s\S]*?field of view: (\d+)/g;
const m = camRegex.exec(content);
console.log("Main Camera FOV:", m ? m[2] : "not found");

// Find all parents of 330585543
let curGo = '330585543';
while (curGo) {
    const trMatch = content.match(new RegExp(`--- !u!4 &(\\d+)[\\s\\S]*?m_GameObject: {fileID: ${curGo}}[\\s\\S]*?m_Father: {fileID: (\\d+)}`));
    if (trMatch) {
        const trId = trMatch[1];
        const fatherTrId = trMatch[2];
        const pMatch = content.match(new RegExp(`--- !u!4 &${trId}[\\s\\S]*?m_LocalPosition: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}[\\s\\S]*?m_LocalRotation: {x: ([^,]+), y: ([^,]+), z: ([^}]+), w: ([^}]+)}`));
        const goMatch = content.match(new RegExp(`--- !u!1 &${curGo}[\\s\\S]*?m_Name: ([^\\n]+)`));
        console.log(`GO "${goMatch?.[1]}" (${curGo}): pos=(${pMatch?.[1]}, ${pMatch?.[2]}, ${pMatch?.[3]}), rot=(${pMatch?.[4]}, ${pMatch?.[5]}, ${pMatch?.[6]}, ${pMatch?.[7]})`);
        
        if (fatherTrId && fatherTrId !== '0') {
            const fGoMatch = content.match(new RegExp(`--- !u!4 &${fatherTrId}[\\s\\S]*?m_GameObject: {fileID: (\\d+)}`));
            curGo = fGoMatch ? fGoMatch[1] : null;
        } else {
            curGo = null;
        }
    } else {
        curGo = null;
    }
}
