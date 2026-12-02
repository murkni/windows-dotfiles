// Voice input for OpenCode Desktop — local whisper.cpp (no cloud, no API key).
// Window part records the microphone; the main process runs whisper-cli.
// The GUI entry must be one self-contained file: the app rejects relative requires,
// and window code must not touch Node globals such as `process`.
const { Plugin, Command, Ipc } = require("@opencode/plugin/gui")
const { Schema } = require("effect")

const MAX_MS = 120000

const Transcribe = Ipc.define({
  id: "voice-whisper.transcribe",
  methods: {
    run: {
      input: Schema.Struct({ wav: Schema.String }),
      output: Schema.String,
    },
  },
})

function wavFromSamples(samples, rate) {
  const buffer = new ArrayBuffer(44 + samples.length * 2)
  const view = new DataView(buffer)
  const write = (offset, text) => {
    for (let i = 0; i < text.length; i++) view.setUint8(offset + i, text.charCodeAt(i))
  }
  write(0, "RIFF")
  view.setUint32(4, 36 + samples.length * 2, true)
  write(8, "WAVE")
  write(12, "fmt ")
  view.setUint32(16, 16, true)
  view.setUint16(20, 1, true)
  view.setUint16(22, 1, true)
  view.setUint32(24, rate, true)
  view.setUint32(28, rate * 2, true)
  view.setUint16(32, 2, true)
  view.setUint16(34, 16, true)
  write(36, "data")
  view.setUint32(40, samples.length * 2, true)
  let offset = 44
  for (let i = 0; i < samples.length; i++) {
    const s = Math.max(-1, Math.min(1, samples[i]))
    view.setInt16(offset, s < 0 ? s * 0x8000 : s * 0x7fff, true)
    offset += 2
  }
  return new Uint8Array(buffer)
}

async function blobToWav(blob) {
  const context = new (window.AudioContext || window.webkitAudioContext)()
  const decoded = await context.decodeAudioData(await blob.arrayBuffer())
  const rate = 16000
  const frames = Math.max(1, Math.ceil(decoded.duration * rate))
  const offline = new OfflineAudioContext(1, frames, rate)
  const source = offline.createBufferSource()
  source.buffer = decoded
  source.connect(offline.destination)
  source.start()
  const rendered = await offline.startRendering()
  try { await context.close() } catch {}
  return wavFromSamples(rendered.getChannelData(0), rate)
}

function toBase64(bytes) {
  let binary = ""
  const chunk = 0x8000
  for (let i = 0; i < bytes.length; i += chunk) {
    binary += String.fromCharCode.apply(null, bytes.subarray(i, i + chunk))
  }
  return btoa(binary)
}

module.exports = Plugin.define({
  setup(ctx) {
    const client = ctx.main(Transcribe)
    let recording = false
    let stream = null
    let recorder = null
    let chunks = []
    let timer = null

    const toast = (title, variant, description) =>
      ctx.toast.show({ title, variant, description, duration: variant === "error" ? 10000 : 4000 })

    async function stop(transcribeIt) {
      const rec = recorder
      const media = stream
      recording = false
      if (timer) clearTimeout(timer)
      timer = null
      recorder = null
      stream = null
      if (!rec) return
      if (media) media.getTracks().forEach((track) => track.stop())
      if (!transcribeIt) {
        try { rec.stop() } catch {}
        toast("Voice input cancelled")
        return
      }
      const loading = ctx.toast.show({ title: "Transcribing with Whisper…", variant: "loading", persistent: true })
      try {
        const blob = await new Promise((resolve) => {
          rec.onstop = () => resolve(new Blob(chunks, { type: rec.mimeType || "audio/webm" }))
          try { rec.stop() } catch { resolve(new Blob(chunks, { type: rec.mimeType || "audio/webm" })) }
        })
        chunks = []
        if (!blob.size) throw new Error("recording is empty — check the microphone")
        const wav = await blobToWav(blob)
        const text = await client.run({ wav: toBase64(wav) }, { signal: ctx.signal })
        loading.dismiss()
        if (!text) {
          toast("Whisper heard nothing", "error", "Speak closer to the microphone and try again")
          return
        }
        const composer = ctx.screen.current()?.composer
        if (!composer) {
          toast("Transcription ready", "success", text)
          return
        }
        composer.insert(text + " ")
        composer.focus()
        toast("Inserted into the prompt", "success", text.length > 120 ? text.slice(0, 120) + "…" : text)
      } catch (error) {
        loading.dismiss()
        toast("Voice input failed", "error", String(error?.message || error))
      }
    }

    async function start() {
      if (!navigator.mediaDevices?.getUserMedia) {
        toast("Microphone unavailable", "error", "This window has no media input API")
        return
      }
      try {
        stream = await navigator.mediaDevices.getUserMedia({
          audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true },
        })
      } catch (error) {
        toast("Microphone permission denied", "error", String(error?.message || error))
        return
      }
      const types = ["audio/webm;codecs=opus", "audio/webm", "audio/ogg;codecs=opus"]
      const mimeType = types.find((t) => window.MediaRecorder?.isTypeSupported?.(t)) || ""
      recorder = mimeType ? new MediaRecorder(stream, { mimeType }) : new MediaRecorder(stream)
      chunks = []
      recorder.ondataavailable = (event) => {
        if (event.data && event.data.size) chunks.push(event.data)
      }
      recorder.start(250)
      recording = true
      timer = setTimeout(() => void stop(true), MAX_MS)
      toast("Recording… press the hotkey again to stop", "default", "Ctrl+Shift+Space")
    }

    ctx.add(Command, () => ({
      id: "dictate",
      title: "Voice input (Whisper)",
      description: "Record speech and insert the local whisper.cpp transcript",
      keywords: "voice mic dictation speech whisper микрофон голос",
      group: "Voice",
      section: "prompt",
      bind: "ctrl+shift+space",
      slash: { name: "voice" },
      enabled: true,
      run: () => (recording ? void stop(true) : void start()),
    }))
  },

  main(ctx) {
    const os = require("node:os")
    const path = require("node:path")
    const fs = require("node:fs")
    const { spawn } = require("node:child_process")

    const root = process.env.VOICE_WHISPER_DIR || path.join(os.homedir(), ".config", "opencode", "whisper")
    const bin = process.env.VOICE_WHISPER_BIN || path.join(root, "bin", "Release", "whisper-cli.exe")
    const model = process.env.VOICE_WHISPER_MODEL || path.join(root, "models", "ggml-small.bin")
    const lang = process.env.VOICE_WHISPER_LANG || "ru"
    const threads = String(Math.max(1, Math.min(8, os.cpus().length - 1)))

    function transcribe(wavBase64) {
      return new Promise((resolve, reject) => {
        if (!fs.existsSync(bin)) return reject(new Error(`whisper-cli.exe not found: ${bin}`))
        if (!fs.existsSync(model)) return reject(new Error(`whisper model not found: ${model}`))
        const file = path.join(os.tmpdir(), `opencode-voice-${Date.now()}.wav`)
        try {
          fs.writeFileSync(file, Buffer.from(wavBase64, "base64"))
        } catch (error) {
          return reject(error)
        }
        const child = spawn(
          bin,
          ["-m", model, "-f", file, "-l", lang, "-t", threads, "-nt", "-np"],
          { cwd: path.dirname(bin), windowsHide: true },
        )
        let out = ""
        let err = ""
        let done = false
        const timer = setTimeout(() => {
          try { child.kill() } catch {}
          finish(new Error("whisper timed out"))
        }, MAX_MS)
        function finish(error, text) {
          if (done) return
          done = true
          clearTimeout(timer)
          try { fs.unlinkSync(file) } catch {}
          if (error) reject(error)
          else resolve(text)
        }
        child.stdout.on("data", (data) => (out += data.toString("utf8")))
        child.stderr.on("data", (data) => (err += data.toString("utf8")))
        child.on("error", (error) => finish(error))
        child.on("close", (code) => {
          if (code !== 0) {
            const detail = (err || out).trim().split("\n").slice(-4).join(" ").slice(0, 400)
            return finish(new Error(`whisper exited with ${code}${detail ? ": " + detail : ""}`))
          }
          const text = out
            .split("\n")
            .map((line) => line.trim())
            .filter((line) => line && !/^\[.*\]$/.test(line) && !/^\(.*\)$/.test(line))
            .join(" ")
            .replace(/\s+/g, " ")
            .trim()
          finish(null, text)
        })
      })
    }

    ctx.provide(Transcribe, {
      run: ({ wav }) => transcribe(wav),
    })
    ctx.log.write("info", `[voice-whisper] ready: ${bin}`)
  },
})
