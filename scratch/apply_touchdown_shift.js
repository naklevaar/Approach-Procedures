const fs = require("fs");

const scenePath = "Assets/Scenes/MainScene.unity";
let content = fs.readFileSync(scenePath, "utf8");

const target = 
`  runwayTouchdownZ: -1500\r\n  runwayRolloutEndZ: -1350`;

const replacement = 
`  runwayTouchdownZ: -1450\r\n  runwayRolloutEndZ: -1300`;

if (!content.includes(target)) {
  // Try with \n
  const targetN = target.replace(/\r\n/g, "\n");
  const replacementN = replacement.replace(/\r\n/g, "\n");
  if (!content.includes(targetN)) {
    console.error("Target not found in MainScene.unity!");
    process.exit(1);
  }
  content = content.replace(targetN, replacementN);
} else {
  content = content.replace(target, replacement);
}

fs.writeFileSync(scenePath, content, "utf8");
console.log("Successfully updated touchdown and rollout in MainScene.unity!");
