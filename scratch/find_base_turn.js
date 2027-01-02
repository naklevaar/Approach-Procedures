const fs = require("fs");
const readline = require("readline");

const logPath = "C:/Users/affan/.gemini/antigravity-ide/brain/63383475-6383-4728-88e9-67bfd2414239/.system_generated/logs/transcript.jsonl";
const fileStream = fs.createReadStream(logPath);
const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

rl.on("line", (line) => {
  if (line.includes("Base_1") || line.includes("Base turn") || line.includes("base turn") || line.includes("Base Turn")) {
    try {
      const obj = JSON.parse(line);
      if (obj.content) {
        if (obj.type === "USER_INPUT" || obj.content.includes("110") || obj.content.includes("Base_1")) {
          console.log("STEP:", obj.step_index, "SOURCE:", obj.source, "TYPE:", obj.type);
          console.log(obj.content.slice(0, 500));
          console.log("----------------------------------------");
        }
      }
    } catch(e) {}
  }
});
