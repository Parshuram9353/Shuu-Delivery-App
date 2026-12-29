/** Synthesized engine / horn / UI sounds via WebAudio (no audio files, fully offline). */
export class GameAudio {
  constructor() {
    this.ctx = null;
    this.engineOsc = null;
    this.engineGain = null;
  }

  unlock() {
    if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
    const AC = window.AudioContext || window.webkitAudioContext;
    if (!AC) return;
    this.ctx = new AC();
    this.engineOsc = this.ctx.createOscillator();
    this.engineOsc.type = 'sawtooth';
    this.engineOsc.frequency.value = 55;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 480;
    this.engineGain = this.ctx.createGain();
    this.engineGain.gain.value = 0;
    this.engineOsc.connect(filter).connect(this.engineGain).connect(this.ctx.destination);
    this.engineOsc.start();
  }

  update(speedNorm, throttle, mounted, hasFuel) {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const t = this.ctx.currentTime;
    const freq = 55 * (0.75 + speedNorm * 1.15 + throttle * 0.25);
    this.engineOsc.frequency.setTargetAtTime(freq, t, 0.06);
    const vol = mounted && hasFuel ? 0.045 + throttle * 0.075 + speedNorm * 0.03 : 0;
    this.engineGain.gain.setTargetAtTime(vol, t, 0.1);
  }

  horn() {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    for (const f of [420, 523]) {
      const o = this.ctx.createOscillator();
      o.type = 'square';
      o.frequency.value = f;
      const g = this.ctx.createGain();
      g.gain.setValueAtTime(0, t);
      g.gain.linearRampToValueAtTime(0.09, t + 0.02);
      g.gain.setValueAtTime(0.09, t + 0.35);
      g.gain.linearRampToValueAtTime(0, t + 0.5);
      o.connect(g).connect(this.ctx.destination);
      o.start(t);
      o.stop(t + 0.52);
    }
  }

  click() {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const o = this.ctx.createOscillator();
    o.type = 'sine';
    o.frequency.value = 900;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.12, t);
    g.gain.exponentialRampToValueAtTime(0.001, t + 0.06);
    o.connect(g).connect(this.ctx.destination);
    o.start(t);
    o.stop(t + 0.07);
  }

  thud(intensity) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const len = Math.floor(this.ctx.sampleRate * 0.2);
    const buf = this.ctx.createBuffer(1, len, this.ctx.sampleRate);
    const data = buf.getChannelData(0);
    let brown = 0;
    for (let i = 0; i < len; i++) {
      brown += (Math.random() * 2 - 1) * 0.12;
      brown *= 0.98;
      data[i] = Math.max(-1, Math.min(1, brown * 3)) * Math.exp(-(i / this.ctx.sampleRate) * 22);
    }
    const src = this.ctx.createBufferSource();
    src.buffer = buf;
    const g = this.ctx.createGain();
    g.gain.value = Math.min(0.5, intensity / 12);
    src.connect(g).connect(this.ctx.destination);
    src.start(t);
  }
}
