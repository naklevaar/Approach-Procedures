const fs = require("fs");
const readline = require("readline");

const logPath = "C:/Users/affan/.gemini/antigravity-ide/brain/63383475-6383-4728-88e9-67bfd2414239/.system_generated/logs/transcript.jsonl";
const fileStream = fs.createReadStream(logPath);
const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

rl.on("line", (line) => {
  if (line.includes('"step_index":4294,')) {
    try {
      const obj = JSON.parse(line);
      const idx = obj.content.indexOf("Base Turn");
      const lines = obj.content.slice(idx).split("\n").slice(0, 20);
      console.log(lines.join("\n"));
    } catch(e) {
      console.error(e);
    }
  }
});
