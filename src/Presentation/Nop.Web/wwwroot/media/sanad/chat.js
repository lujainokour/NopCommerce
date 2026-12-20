(function () {
  // Full-bleed sections must match the visible width (without the scrollbar), not 100vw.
  function setVw() { document.documentElement.style.setProperty('--okaz-vw', document.documentElement.clientWidth + 'px'); }
  setVw(); window.addEventListener('resize', setVw); window.addEventListener('load', setVw);
  if (document.getElementById('okaz-chat')) return;
  var rtlRe = /[\u0600-\u06FF]/;
  var root = document.createElement('div');
  root.id = 'okaz-chat';
  root.innerHTML =
    '<button type="button" class="okaz-chat-fab" aria-label="Open OKAZ assistant" aria-expanded="false">' +
      '<svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8.5 22V9.5a4.75 4.75 0 0 1 9.5 0V11"/><path d="M6.5 22h4" stroke-width="2.4"/></svg>' +
    '</button>' +
    '<section class="okaz-chat-panel" role="dialog" aria-label="OKAZ assistant" hidden>' +
      '<header><strong>OKAZ Assistant</strong><button type="button" class="okaz-chat-close" aria-label="Close chat">&times;</button></header>' +
      '<div class="okaz-chat-log" role="log" aria-live="polite"></div>' +
      '<div class="okaz-chat-chips"></div>' +
      '<form class="okaz-chat-form" autocomplete="off"><input type="text" maxlength="240" placeholder="Ask me anything…" aria-label="Your message"><button type="submit" aria-label="Send">&#10148;</button></form>' +
    '</section>';
  document.body.appendChild(root);

  var fab = root.querySelector('.okaz-chat-fab'), panel = root.querySelector('.okaz-chat-panel'),
      log = root.querySelector('.okaz-chat-log'), form = root.querySelector('form'),
      input = form.querySelector('input'), chips = root.querySelector('.okaz-chat-chips');
  var greeted = false;

  function add(cls, text) {
    var d = document.createElement('div');
    d.className = 'okaz-msg ' + cls;
    d.textContent = text;
    if (rtlRe.test(text)) d.setAttribute('dir', 'rtl');
    log.appendChild(d);
    log.scrollTop = log.scrollHeight;
    return d;
  }
  function addLinks(links) {
    if (!links || !links.length) return;
    var w = document.createElement('div'); w.className = 'okaz-msg-links';
    links.forEach(function (l) { var a = document.createElement('a'); a.href = l.url; a.textContent = l.text; w.appendChild(a); });
    log.appendChild(w); log.scrollTop = log.scrollHeight;
  }
  function addItems(items) {
    (items || []).forEach(function (it) {
      var a = document.createElement('a'); a.className = 'okaz-chat-item'; a.href = it.url;
      var img = document.createElement('img'); img.src = it.image; img.alt = '';
      var col = document.createElement('span');
      var n = document.createElement('strong'); n.textContent = it.name;
      var s = document.createElement('small'); s.textContent = it.category + ' · ' + Number(it.price).toFixed(2) + ' JOD';
      col.appendChild(n); col.appendChild(s); a.appendChild(img); a.appendChild(col);
      log.appendChild(a);
    });
    log.scrollTop = log.scrollHeight;
  }
  async function send(text) {
    text = (text || '').trim();
    if (!text) return;
    add('me', text);
    chips.hidden = true;
    var typing = add('bot typing', '…');
    try {
      var r = await fetch('/okaz/chat?q=' + encodeURIComponent(text));
      if (!r.ok) throw new Error('bad');
      var d = await r.json();
      typing.remove();
      add('bot', d.reply);
      addItems(d.items); addLinks(d.links);
    } catch (e) {
      typing.remove();
      add('bot', 'Sorry, something went wrong. Please try again in a moment.');
    }
  }
  function open(v) {
    panel.hidden = !v;
    fab.setAttribute('aria-expanded', String(v));
    root.classList.toggle('open', v);
    if (v) {
      if (!greeted) {
        greeted = true;
        add('bot', 'Hi! I\u2019m the OKAZ assistant. Ask me about delivery, payment, vouchers or our canes, or tell me what you need. English or Arabic.');
        ['Delivery cost', 'How can I pay?', 'Any discount code?', 'Folding cane for travel under 35'].forEach(function (t) {
          var b = document.createElement('button'); b.type = 'button'; b.textContent = t;
          b.addEventListener('click', function () { send(t); });
          chips.appendChild(b);
        });
      }
      setTimeout(function () { input.focus(); }, 50);
    }
  }
  fab.addEventListener('click', function () { open(panel.hidden); });
  root.querySelector('.okaz-chat-close').addEventListener('click', function () { open(false); });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && !panel.hidden) open(false); });
  form.addEventListener('submit', function (e) { e.preventDefault(); var v = input.value; input.value = ''; send(v); });
})();
