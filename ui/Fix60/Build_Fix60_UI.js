// Fix60 UI: Esc closes the War Room (or leaves the World Map first) instead of opening the game's pause menu.
// The backend blocks the vanilla "Pause Menu" action while the War Room is open and counts Esc presses in
// the WarSkylinesII.WarRoomEscape binding; the War Room reacts to each new count.
// Usage: node Build_Fix60_UI.js FIX59_MJS OUTPUT_MJS
const fs = require('fs');
const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node Build_Fix60_UI.js FIX59_MJS OUTPUT_MJS');
let s = fs.readFileSync(src, 'utf8');
if (s.includes('Fix60 UI:')) throw new Error('input already has Fix60');

function replace(oldText, newText) {
  const n = s.split(oldText).length - 1;
  if (n !== 1) throw new Error('expected 1 match, found ' + n + ': ' + oldText.slice(0, 120));
  s = s.replace(oldText, () => newText);
}

replace(
  `const settingsBinding = api.bindValue(NS,"SettingsState",'{"ready":false}');\n`,
  `const settingsBinding = api.bindValue(NS,"SettingsState",'{"ready":false}');\n` +
  `// Fix60 UI: Esc presses counted by the backend while the War Room is open.\n` +
  `const warRoomEscapeBinding = api.bindValue(NS,"WarRoomEscape",0);\n`);

replace(
  `  React.useEffect(()=>{
    if(activePage!==6)return;
    const onKey=e=>{const key=String(e&&e.key||"");if(key==="Escape"||Number(e&&e.keyCode)===27){changePage(0);}};
    window.addEventListener("keydown",onKey);
    return()=>window.removeEventListener("keydown",onKey);
  },[activePage]);
`,
  `  // Fix60 UI: Esc leaves the World Map first, then closes the War Room. The game's pause menu stays shut.
  const escapeCount=Number(api.useValue(warRoomEscapeBinding))||0;
  const escapeSeenRef=React.useRef(escapeCount);
  const activePageRef=React.useRef(activePage);activePageRef.current=activePage;
  React.useEffect(()=>{
    if(escapeCount===escapeSeenRef.current)return;
    escapeSeenRef.current=escapeCount;
    if(activePageRef.current===6)changePage(0);else if(typeof onClose==="function")onClose();
  },[escapeCount]);
`);

fs.writeFileSync(out, s);
console.log('FIX60 UI written ' + out + ' bytes=' + Buffer.byteLength(s));
