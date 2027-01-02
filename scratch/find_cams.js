const fs = require('fs');
const content = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find all Camera components
const camRegex = /--- !u!20 &(\d+)[\s\S]*?m_GameObject: \{fileID: (\d+)\}/g;
let match;
while ((match = camRegex.exec(content)) !== null) {
    const camId = match[1];
    const goId = match[2];
    
    // Find GameObject name
    const goRegex = new RegExp(`--- !u!1 &${goId}[\\s\\S]*?m_Name: ([^\\n]+)[\\s\\S]*?m_Component:[\\s\\S]*?component: \\{fileID: (\\d+)\\}`, 'g');
    const goMatch = goRegex.exec(content);
    const goName = goMatch ? goMatch[1] : 'Unknown';
    const transformId = goMatch ? goMatch[2] : null;
    
    let pos = 'unknown', rot = 'unknown';
    if (transformId) {
        const trRegex = new RegExp(`--- !u!4 &${transformId}[\\s\\S]*?m_LocalRotation: \\{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\\}[\\s\\S]*?m_LocalPosition: \\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\\}`, 'g');
        const trMatch = trRegex.exec(content);
        if (trMatch) {
            rot = `(${trMatch[1]}, ${trMatch[2]}, ${trMatch[3]}, ${trMatch[4]})`;
            pos = `(${trMatch[5]}, ${trMatch[6]}, ${trMatch[7]})`;
        }
    }
    console.log(`Camera: ${goName} (GO: ${goId}), Pos: ${pos}, Rot: ${rot}`);
}
