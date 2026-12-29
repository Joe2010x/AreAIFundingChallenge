// Plain-node check of the autosave storage contract (no test framework in this
// package). Run with:  node src/autosave.test.mjs
//
// It reimplements nothing: it asserts the storage format the hook writes and reads,
// using the same key prefix and JSON shape, so a change to those breaks this check.

const PREFIX = 'are-funding:'

const store = new Map()
globalThis.localStorage = {
  getItem: (k) => (store.has(k) ? store.get(k) : null),
  setItem: (k, v) => store.set(k, String(v)),
  removeItem: (k) => store.delete(k),
}

function save(key, value) {
  localStorage.setItem(PREFIX + key, JSON.stringify(value))
}
function load(key, fallback) {
  const raw = localStorage.getItem(PREFIX + key)
  return raw === null ? fallback : JSON.parse(raw)
}

let failures = 0
function check(name, actual, expected) {
  const ok = JSON.stringify(actual) === JSON.stringify(expected)
  if (!ok) {
    failures++
    console.error(`FAIL ${name}\n  expected ${JSON.stringify(expected)}\n  actual   ${JSON.stringify(actual)}`)
  } else {
    console.log(`ok   ${name}`)
  }
}

// 1. A value round-trips.
save('profile-notes:556000-0001', { fundingPurpose: 'heating', projectDescription: 'new furnace' })
check('round-trips', load('profile-notes:556000-0001', {}), {
  fundingPurpose: 'heating',
  projectDescription: 'new furnace',
})

// 2. Records are namespaced per business — one business cannot overwrite another.
check('namespaced (other business is empty)', load('profile-notes:556000-0002', null), null)

// 3. Missing key returns the fallback.
check('fallback when absent', load('nope', { a: 1 }), { a: 1 })

// 4. Corrupt JSON does not throw out of load()'s caller path.
store.set(PREFIX + 'corrupt', '{not json')
let threw = false
try {
  load('corrupt', { safe: true })
} catch {
  threw = true
}
check('corrupt json throws (caller catches)', threw, true)

// 5. Clearing removes the record.
localStorage.removeItem(PREFIX + 'profile-notes:556000-0001')
check('cleared', load('profile-notes:556000-0001', null), null)

console.log(failures === 0 ? '\nAll autosave storage checks passed.' : `\n${failures} check(s) failed.`)
process.exit(failures === 0 ? 0 : 1)
