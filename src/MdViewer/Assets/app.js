(function () {
  'use strict';

  const host = window.chrome && window.chrome.webview;
  const content = document.getElementById('content');
  const tocList = document.getElementById('toc-list');
  const baseEl = document.querySelector('base');
  const tocNav = document.getElementById('toc');
  const tocTitle = tocNav.querySelector('.toc-title');

  // 화면 문구. 호스트가 'lang' 메시지로 현재 언어 문구를 보낸다.
  let S = { toc: 'Contents', noHeadings: 'No headings', copy: 'Copy', copied: 'Copied', tocResize: '' };

  function post(msg) {
    if (host) host.postMessage(msg);
  }

  // ---------- 렌더링 ----------
  function render(msg) {
    const keepScroll = !!msg.keepScroll;
    const scrollY = window.scrollY;

    document.title = msg.title || 'MD Viewer';
    baseEl.href = msg.baseHref || 'https://app.mdviewer/';
    content.innerHTML = msg.html || '';

    highlightCode();
    addCopyButtons();
    buildToc();

    if (keepScroll) {
      window.scrollTo(0, scrollY);
    } else if (msg.anchor) {
      scrollToAnchor(msg.anchor);
    } else {
      window.scrollTo(0, 0);
    }
    updateActiveToc();
  }

  function highlightCode() {
    if (!window.hljs) return;
    content.querySelectorAll('pre code').forEach(function (el) {
      const cls = Array.from(el.classList).find(c => c.startsWith('language-'));
      const lang = cls ? cls.substring('language-'.length) : null;
      if (lang && !hljs.getLanguage(lang)) return; // 모르는 언어는 그대로 둔다
      try { hljs.highlightElement(el); } catch (e) { /* 무시 */ }
    });
  }

  function addCopyButtons() {
    content.querySelectorAll('pre').forEach(function (pre) {
      const btn = document.createElement('button');
      btn.className = 'copy-btn';
      btn.type = 'button';
      btn.textContent = S.copy;
      btn.addEventListener('click', function (e) {
        e.stopPropagation();
        const code = pre.querySelector('code');
        const text = (code || pre).innerText;
        function done() {
          btn.textContent = S.copied;
          setTimeout(function () { btn.textContent = S.copy; }, 1200);
        }
        navigator.clipboard.writeText(text).then(done, function () {
          post({ type: 'copy', text: text });
          done();
        });
      });
      pre.appendChild(btn);
    });
  }

  // ---------- 목차 ----------
  let headings = [];

  function buildToc() {
    tocList.innerHTML = '';
    headings = Array.from(content.querySelectorAll('h1, h2, h3, h4'));
    if (headings.length === 0) {
      const li = document.createElement('li');
      li.className = 'empty';
      li.textContent = S.noHeadings;
      tocList.appendChild(li);
      return;
    }
    const minLevel = Math.min.apply(null, headings.map(h => +h.tagName[1]));
    headings.forEach(function (h, i) {
      if (!h.id) h.id = 'mdv-heading-' + i;
      const level = +h.tagName[1] - minLevel + 1;
      const li = document.createElement('li');
      li.className = 'l' + Math.min(level, 4);
      const a = document.createElement('a');
      a.href = '#' + h.id;
      a.textContent = h.textContent;
      a.title = h.textContent;
      a.dataset.target = h.id;
      li.appendChild(a);
      tocList.appendChild(li);
    });
  }

  function updateActiveToc() {
    if (!document.body.classList.contains('toc-visible') || headings.length === 0) return;
    let current = headings[0];
    for (const h of headings) {
      if (h.getBoundingClientRect().top <= 80) current = h; else break;
    }
    tocList.querySelectorAll('a').forEach(function (a) {
      const on = a.dataset.target === current.id;
      a.classList.toggle('active', on);
      if (on) a.scrollIntoView({ block: 'nearest' });
    });
  }

  let scrollTimer = 0;
  window.addEventListener('scroll', function () {
    if (scrollTimer) return;
    scrollTimer = setTimeout(function () { scrollTimer = 0; updateActiveToc(); }, 60);
  }, { passive: true });

  function setToc(msg) {
    document.body.classList.toggle('toc-visible', !!msg.visible);
    if (msg.width) setTocWidth(msg.width, true);
    updateActiveToc();
  }

  // ---------- 목차 너비 조절 ----------
  // 오른쪽 끝 손잡이를 끌거나 키보드 ←/→ 로 바꾸고, 두 번 클릭하면 기본 너비로 되돌린다.
  // 바뀐 너비는 호스트로 보내 설정에 저장한다.
  const DEFAULT_TOC_WIDTH = 260;
  const MIN_TOC_WIDTH = 160;
  const resizer = document.getElementById('toc-resizer');
  let tocWidth = DEFAULT_TOC_WIDTH;

  function clampTocWidth(w) {
    const max = Math.max(MIN_TOC_WIDTH, Math.floor(window.innerWidth * 0.7));
    return Math.round(Math.min(Math.max(w, MIN_TOC_WIDTH), max));
  }

  // 끌 때는 창 너비에 맞춰 제한하고, 저장된 값을 복원할 때는 그대로 둔다 (CSS 의 clamp 가 창에 맞춘다).
  function setTocWidth(w, restore) {
    tocWidth = restore ? Math.max(MIN_TOC_WIDTH, Math.round(w)) : clampTocWidth(w);
    document.documentElement.style.setProperty('--toc-width', tocWidth + 'px');
    resizer.setAttribute('aria-valuenow', String(tocWidth));
  }

  function saveTocWidth() { post({ type: 'tocWidth', width: tocWidth }); }

  resizer.addEventListener('pointerdown', function (e) {
    if (e.button !== 0) return;
    e.preventDefault();
    resizer.setPointerCapture(e.pointerId);
    document.body.classList.add('toc-resizing');
  });
  resizer.addEventListener('pointermove', function (e) {
    if (!resizer.hasPointerCapture(e.pointerId)) return;
    setTocWidth(e.clientX);
  });
  function endResize(e) {
    if (!resizer.hasPointerCapture(e.pointerId)) return;
    resizer.releasePointerCapture(e.pointerId);
    document.body.classList.remove('toc-resizing');
    saveTocWidth();
  }
  resizer.addEventListener('pointerup', endResize);
  resizer.addEventListener('pointercancel', endResize);
  resizer.addEventListener('dblclick', function () {
    setTocWidth(DEFAULT_TOC_WIDTH);
    saveTocWidth();
  });
  resizer.addEventListener('keydown', function (e) {
    const step = e.shiftKey ? 50 : 20;
    if (e.key === 'ArrowLeft') setTocWidth(tocWidth - step);
    else if (e.key === 'ArrowRight') setTocWidth(tocWidth + step);
    else if (e.key === 'Home') setTocWidth(DEFAULT_TOC_WIDTH);
    else return;
    e.preventDefault();
    saveTocWidth();
  });

  // ---------- 언어 ----------
  function setLanguage(msg) {
    S = Object.assign({}, S, msg.strings || {});
    tocNav.lang = msg.lang || 'en'; // 본문(문서) 언어는 그대로 두고 UI 부분만 바꾼다
    tocTitle.textContent = S.toc;
    tocNav.setAttribute('aria-label', S.toc);
    resizer.title = S.tocResize;
    resizer.setAttribute('aria-label', S.tocResize);
    content.querySelectorAll('.copy-btn').forEach(function (b) { b.textContent = S.copy; });
    const empty = tocList.querySelector('li.empty');
    if (empty) empty.textContent = S.noHeadings;
  }

  // ---------- 링크 ----------
  function scrollToAnchor(id) {
    let decoded = id;
    try { decoded = decodeURIComponent(id); } catch (e) { /* 무시 */ }
    const el = document.getElementById(decoded) || document.getElementsByName(decoded)[0];
    if (el) el.scrollIntoView({ block: 'start' });
  }

  document.addEventListener('click', function (e) {
    const a = e.target.closest('a[href]');
    if (!a) return;
    const raw = a.getAttribute('href');
    e.preventDefault();
    if (raw.startsWith('#')) {
      scrollToAnchor(raw.substring(1));
      return;
    }
    post({ type: 'link', href: a.href });
  });

  // 작업 목록 체크박스는 읽기 전용
  document.addEventListener('click', function (e) {
    if (e.target.matches('input[type=checkbox]')) e.preventDefault();
  }, true);

  // ---------- 호스트 메시지 ----------
  if (host) {
    host.addEventListener('message', function (e) {
      const msg = e.data;
      if (!msg || !msg.type) return;
      switch (msg.type) {
        case 'render': render(msg); break;
        case 'toc': setToc(msg); break;
        case 'lang': setLanguage(msg); break;
      }
    });
  }

  post({ type: 'ready' });
})();
