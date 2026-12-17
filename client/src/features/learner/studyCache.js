// Owned by one signed-in learner. Only cache small, explicitly selected GETs.
export function createStudyCache(read, maxAge = 45000) {
  const entries = new Map();
  function current(path) {
    const entry = entries.get(path);
    if (entry && (entry.pending || Date.now() < entry.until)) return entry;
  }

  return {
    peek: path => current(path)?.value,
    clear: () => entries.clear(),
    load(path) {
      const hit = current(path);
      if (hit) return hit.pending ?? Promise.resolve(hit.value);
      const entry = {};
      entries.set(path, entry);
      if (entries.size > 24) entries.delete(entries.keys().next().value);
      entry.pending = read(path).then(
        value => {
          // A cleared entry stays detached, even if an older GET finishes last.
          entry.value = value;
          entry.until = Date.now() + maxAge;
          entry.pending = null;
          return value;
        },
        error => {
          if (entries.get(path) === entry) entries.delete(path);
          throw error;
        }
      );
      return entry.pending;
    },
  };
}
