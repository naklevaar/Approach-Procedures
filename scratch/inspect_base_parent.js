const fs = require("fs");
const text = fs.readFileSync("Assets/Scenes/MainScene.unity", "utf8");

// find 277959359
const pIdx = text.indexOf("&277959359\n");
if (pIdx !== -1) {
  const pEnd = text.indexOf("--- !u!", pIdx + 10);
  console.log(text.slice(pIdx, pEnd));
  
  // Find GameObject for 277959359
  const m = text.slice(pIdx, pEnd).match(/m_GameObject: {fileID: (\d+)}/);
  if (m) {
    const goIdx = text.indexOf("&" + m[1] + "\n");
    const goEnd = text.indexOf("--- !u!", goIdx + 10);
    console.log(text.slice(goIdx, goEnd));
  }
}
