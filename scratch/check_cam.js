const fs = require('fs');

const scene = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find Camera components or GameObjects
const matches = [...scene.matchAll(/m_Name: (Main Camera|Camera|Slide_10|Scene_11[^\n]*)\n[\s\S]*?m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\n\s*m_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}/g)];

for (const m of matches) {
  console.log(`Name: ${m[1]}, Pos: (${m[2]}, ${m[3]}, ${m[4]}), Rot: (${m[5]}, ${m[6]}, ${m[7]}, ${m[8]})`);
}
