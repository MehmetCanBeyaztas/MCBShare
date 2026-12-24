// PC'nin adı (ör. masam.local) IP değişse de aynı kalır ama her telefon onu çözemez.
// Ad bu telefonda çalışıyorsa "ad:port", çalışmıyorsa sayfanın açıldığı adres döner.
async function bestHost(name) {
  if (!name || location.hostname === name) return location.host;
  const host = location.port ? `${name}:${location.port}` : name;
  const abort = new AbortController();
  const timer = setTimeout(() => abort.abort(), 3000);
  try {
    await fetch(`http://${host}/icon.svg`, { mode: 'no-cors', signal: abort.signal });
    return host;
  } catch {
    return location.host;
  } finally {
    clearTimeout(timer);
  }
}
