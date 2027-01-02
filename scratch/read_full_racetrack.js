const fs = require("fs");
const readline = require("readline");

const logPath = "C:/Users/affan/.gemini/antigravity-ide/brain/63383475-6383-4728-88e9-67bfd2414239/.system_generated/logs/transcript_full.jsonl";
const fileStream = fs.createReadStream(logPath);
const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

rl.on("line", (line) => {
  if (line.includes('"step_index":4294,')) {
    try {
      const obj = JSON.parse(line);
      const idx = obj.content.indexOf("Race track pattern");
      const sub = obj.content.slice(idx, idx + 1500);
      console.log(sub);
    } catch(e) {
      console.error(e);
    }
  }
});
