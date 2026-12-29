/** DOM HUD + multi-touch controls + keyboard. All buttons drive real input channels. */
export function createUI(root) {
  root.innerHTML = `
    <div id="hud">
      <div id="topbar"><span id="district">Indiranagar Starter District</span></div>
      <button id="pauseBtn" data-edge="pause">II</button>
      <div id="hintbar"><span id="hint"></span></div>
      <div id="leftControls">
        <button class="ctl horn" data-edge="horn">HORN</button>
        <div class="row">
          <button class="ctl big" data-hold="left">&lt;</button>
          <button class="ctl big" data-hold="right">&gt;</button>
        </div>
      </div>
      <div id="rightControls">
        <button class="ctl ride" data-edge="interact"><span id="interactLabel">GET OFF</span></button>
        <div class="row">
          <button class="ctl brake" data-hold="brake">BRAKE</button>
          <button class="ctl gas" data-hold="gas">GAS</button>
        </div>
      </div>
      <div id="dash">
        <div id="speedRow"><span id="speed">0</span><span id="unit">km/h</span></div>
        <div class="gauge"><span>FUEL</span><div class="bar"><div id="fuelFill"></div></div></div>
        <div class="gauge"><span>DMG</span><div class="bar"><div id="dmgFill"></div></div></div>
      </div>
      <div id="kbdHelp">WASD / Arrows drive &nbsp;·&nbsp; E ride / get off &nbsp;·&nbsp; H horn &nbsp;·&nbsp; Esc pause</div>
    </div>
    <div id="pauseOverlay" class="hidden">
      <div id="pauseBox">
        <h1>PAUSED</h1>
        <button id="resumeBtn">RESUME</button>
        <button id="respawnBtn">RESPAWN</button>
        <button id="quitBtn">QUIT</button>
      </div>
    </div>
    <div id="startOverlay">
      <h1>FOOD DELIVERY<br>SIMULATOR</h1>
      <p>Low-poly Indian city · Scooter physics · Refuel &amp; repair</p>
      <button id="startBtn">TAP TO START</button>
      <p class="sub">Milestone 1 · device preview</p>
    </div>
    <div id="rotateOverlay"><p>Please rotate your device to landscape</p></div>
  `;

  const $ = (id) => root.querySelector('#' + id);
  const input = {
    steer: 0, throttle: 0, brake: 0,
    hornPressed: false, interactPressed: false, pausePressed: false,
  };
  const keys = { up: false, down: false, left: false, right: false };
  const touch = { left: false, right: false, gas: false, brake: false };

  const KEYMAP = {
    KeyW: 'up', ArrowUp: 'up',
    KeyS: 'down', ArrowDown: 'down',
    KeyA: 'left', ArrowLeft: 'left',
    KeyD: 'right', ArrowRight: 'right',
  };
  window.addEventListener('keydown', (e) => {
    if (KEYMAP[e.code]) { keys[KEYMAP[e.code]] = true; e.preventDefault(); }
    if (e.repeat) return;
    if (e.code === 'KeyE') input.interactPressed = true;
    if (e.code === 'KeyH') input.hornPressed = true;
    if (e.code === 'Escape') input.pausePressed = true;
  });
  window.addEventListener('keyup', (e) => {
    if (KEYMAP[e.code]) { keys[KEYMAP[e.code]] = false; e.preventDefault(); }
  });

  for (const btn of root.querySelectorAll('[data-hold]')) {
    const ch = btn.dataset.hold;
    const down = (e) => {
      e.preventDefault();
      try { btn.setPointerCapture(e.pointerId); } catch (_) {}
      touch[ch] = true;
      btn.classList.add('pressed');
    };
    const up = () => { touch[ch] = false; btn.classList.remove('pressed'); };
    btn.addEventListener('pointerdown', down);
    btn.addEventListener('pointerup', up);
    btn.addEventListener('pointercancel', up);
    btn.addEventListener('lostpointercapture', up);
    btn.addEventListener('contextmenu', (e) => e.preventDefault());
  }
  for (const btn of root.querySelectorAll('[data-edge]')) {
    btn.addEventListener('pointerdown', (e) => {
      e.preventDefault();
      input[btn.dataset.edge + 'Pressed'] = true;
      btn.classList.add('pressed');
      setTimeout(() => btn.classList.remove('pressed'), 120);
    });
    btn.addEventListener('contextmenu', (e) => e.preventDefault());
  }

  let flashMsg = null;
  let flashExpiry = 0;

  return {
    input,
    poll() {
      const kSteer = (keys.right ? 1 : 0) - (keys.left ? 1 : 0);
      const tSteer = (touch.right ? 1 : 0) - (touch.left ? 1 : 0);
      input.steer = Math.abs(kSteer) >= Math.abs(tSteer) ? kSteer : tSteer;
      input.throttle = Math.max(keys.up ? 1 : 0, touch.gas ? 1 : 0);
      input.brake = Math.max(keys.down ? 1 : 0, touch.brake ? 1 : 0);
    },
    clearTouch() {
      touch.left = touch.right = touch.gas = touch.brake = false;
      for (const b of root.querySelectorAll('.pressed')) b.classList.remove('pressed');
    },
    flash(msg) { flashMsg = msg; flashExpiry = performance.now() + 2500; },
    flashMessage() {
      if (flashMsg && performance.now() < flashExpiry) return flashMsg;
      flashMsg = null;
      return null;
    },
    hud: {
      setSpeed: (v) => { $('speed').textContent = v; },
      setFuel: (f) => {
        const el = $('fuelFill');
        el.style.width = (f * 100).toFixed(1) + '%';
        el.style.background = f > 0.5 ? '#4dd966' : f > 0.25 ? '#f2cc40' : '#e64d3d';
      },
      setDamage: (d) => { $('dmgFill').style.width = (d * 100).toFixed(1) + '%'; },
      setHint: (t) => { $('hint').textContent = t; },
      setInteract: (t) => { $('interactLabel').textContent = t; },
    },
    showPause: (p) => $('pauseOverlay').classList.toggle('hidden', !p),
    showStart: () => $('startOverlay').classList.remove('hidden'),
    onStart: (cb) => $('startBtn').addEventListener('pointerdown', (e) => {
      e.preventDefault();
      $('startOverlay').classList.add('hidden');
      cb();
    }),
    onPauseButtons: ({ resume, respawn, quit }) => {
      $('resumeBtn').addEventListener('pointerdown', (e) => { e.preventDefault(); resume(); });
      $('respawnBtn').addEventListener('pointerdown', (e) => { e.preventDefault(); respawn(); });
      $('quitBtn').addEventListener('pointerdown', (e) => { e.preventDefault(); quit(); });
    },
  };
}
