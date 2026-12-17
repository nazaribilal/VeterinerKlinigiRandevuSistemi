(function () {
    const form = document.getElementById('asistanForm');
    const input = document.getElementById('asistanGirdi');
    const sendBtn = document.getElementById('asistanGonderBtn');
    const list = document.getElementById('asistanMesajAlani');
    const quickBar = document.getElementById('asistanHizliKomutlar');

    if (!form || !input || !sendBtn || !list) {
        return;
    }

    let csrfTokenCache = null;

    async function getCsrfToken(forceRefresh) {
        if (csrfTokenCache && !forceRefresh) {
            return csrfTokenCache;
        }
        const resp = await fetch('/api/guvenlik/antiforgery-token', { credentials: 'include' });
        if (!resp.ok) {
            throw new Error('Oturum doğrulama anahtarı alınamadı. Lütfen sayfayı yenileyip tekrar giriş yapın.');
        }
        const data = await resp.json();
        csrfTokenCache = data.requestToken;
        return csrfTokenCache;
    }

    async function postJsonWithCsrf(url, bodyObj) {
        let token = await getCsrfToken(false);
        let resp = await fetch(url, {
            method: 'POST',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-TOKEN': token
            },
            body: JSON.stringify(bodyObj)
        });

        if (resp.status === 400) {
            token = await getCsrfToken(true);
            resp = await fetch(url, {
                method: 'POST',
                credentials: 'include',
                headers: {
                    'Content-Type': 'application/json',
                    'X-CSRF-TOKEN': token
                },
                body: JSON.stringify(bodyObj)
            });
        }

        return resp;
    }

    function scrollToBottom() {
        list.scrollTop = list.scrollHeight;
    }

    function appendUserMessage(text) {
        const box = document.createElement('div');
        box.className = 'asistan-msg asistan-msg-user shadow-sm';

        const textEl = document.createElement('div');
        textEl.className = 'small asistan-msg-text';
        textEl.textContent = text;
        box.appendChild(textEl);

        list.appendChild(box);
        scrollToBottom();
    }

    function appendAssistantMessage(data) {
        const box = document.createElement('div');
        box.className = 'asistan-msg asistan-msg-bot shadow-sm';

        const header = document.createElement('div');
        header.className = 'd-flex flex-wrap align-items-center justify-content-between gap-1 mb-1';

        const title = document.createElement('span');
        title.className = 'small text-teal fw-semibold';
        title.textContent = 'MCP Demo Asistanı';
        header.appendChild(title);

        if (data.kullanilanMcpAraci) {
            const badge = document.createElement('span');
            badge.className = 'badge text-bg-light border text-secondary asistan-tool-badge';
            badge.textContent = 'MCP: ' + data.kullanilanMcpAraci;
            header.appendChild(badge);
        }

        box.appendChild(header);

        const body = document.createElement('div');
        body.className = 'small asistan-msg-text';
        body.textContent = data.yanit || 'İşlem tamamlandı.';
        box.appendChild(body);

        if (data.bekleyenRandevuOnayi) {
            box.appendChild(buildConfirmationCard(data.bekleyenRandevuOnayi));
        }

        list.appendChild(box);
        scrollToBottom();
    }

    function buildConfirmationCard(onay) {
        const card = document.createElement('div');
        card.className = 'border rounded-3 p-3 bg-light mt-2';

        const heading = document.createElement('div');
        heading.className = 'small fw-bold text-dark mb-2';
        heading.textContent = 'Randevu Oluşturma Onayı (randevu_olustur)';
        card.appendChild(heading);

        const ul = document.createElement('ul');
        ul.className = 'list-unstyled small text-secondary mb-3 d-grid gap-1';

        const rows = [
            ['Evcil Hayvan', onay.evcilHayvanAd],
            ['Klinik', onay.klinikAd],
            ['Hizmet', onay.hizmetAd + ' (' + onay.sureDakika + ' dk · ' + Number(onay.ucret).toLocaleString('tr-TR', { minimumFractionDigits: 2 }) + ' TL)'],
            ['Veteriner', onay.veterinerAdSoyad],
            ['Tarih / Saat', onay.gorunenTarihSaat]
        ];

        rows.forEach(function (pair) {
            const li = document.createElement('li');
            const strong = document.createElement('strong');
            strong.textContent = pair[0] + ': ';
            li.appendChild(strong);
            li.appendChild(document.createTextNode(pair[1] || ''));
            ul.appendChild(li);
        });
        card.appendChild(ul);

        const actions = document.createElement('div');
        actions.className = 'd-flex flex-wrap gap-2';

        const confirmBtn = document.createElement('button');
        confirmBtn.type = 'button';
        confirmBtn.className = 'btn btn-teal btn-sm fw-semibold';
        confirmBtn.textContent = 'Onayla ve Randevuyu Oluştur';

        const cancelBtn = document.createElement('button');
        cancelBtn.type = 'button';
        cancelBtn.className = 'btn btn-outline-secondary btn-sm';
        cancelBtn.textContent = 'Vazgeç';

        confirmBtn.addEventListener('click', async function () {
            confirmBtn.disabled = true;
            cancelBtn.disabled = true;
            confirmBtn.textContent = 'Oluşturuluyor...';
            try {
                const resp = await postJsonWithCsrf('/api/asistan/randevu-onayla', {
                    evcilHayvanId: onay.evcilHayvanId,
                    hizmetId: onay.hizmetId,
                    veterinerId: onay.veterinerId,
                    klinikId: onay.klinikId,
                    baslangicTarihSaat: onay.baslangicTarihSaat,
                    aciklama: onay.aciklama,
                    onaylandi: true
                });
                const payload = await resp.json().catch(function () { return null; });
                if (!resp.ok) {
                    appendAssistantMessage({
                        yanit: (payload && payload.mesaj) ? payload.mesaj : 'Randevu oluşturulamadı (HTTP ' + resp.status + ').',
                        kullanilanMcpAraci: 'randevu_olustur'
                    });
                } else {
                    appendAssistantMessage(payload);
                }
                actions.remove();
            } catch (err) {
                appendAssistantMessage({
                    yanit: err && err.message ? err.message : 'Bağlantı hatası oluştu.'
                });
                confirmBtn.disabled = false;
                cancelBtn.disabled = false;
                confirmBtn.textContent = 'Onayla ve Randevuyu Oluştur';
            }
        });

        cancelBtn.addEventListener('click', function () {
            actions.remove();
            appendAssistantMessage({
                yanit: 'Randevu oluşturma işlemi iptal edildi; veritabanında herhangi bir değişiklik yapılmadı.'
            });
        });

        actions.appendChild(confirmBtn);
        actions.appendChild(cancelBtn);
        card.appendChild(actions);

        return card;
    }

    async function sendPrompt(text) {
        const clean = (text || '').trim();
        if (!clean) {
            return;
        }

        appendUserMessage(clean);
        input.value = '';
        input.disabled = true;
        sendBtn.disabled = true;

        try {
            const resp = await postJsonWithCsrf('/api/asistan/mesaj', { mesaj: clean });
            const payload = await resp.json().catch(function () { return null; });
            if (!resp.ok) {
                appendAssistantMessage({
                    yanit: (payload && payload.mesaj) ? payload.mesaj : 'İstek işlenemedi (HTTP ' + resp.status + ').'
                });
            } else {
                appendAssistantMessage(payload);
            }
        } catch (err) {
            appendAssistantMessage({
                yanit: err && err.message ? err.message : 'Sunucuya bağlanılamadı.'
            });
        } finally {
            input.disabled = false;
            sendBtn.disabled = false;
            input.focus();
        }
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        sendPrompt(input.value);
    });

    if (quickBar) {
        quickBar.addEventListener('click', function (e) {
            const btn = e.target.closest('button[data-asistan-komut]');
            if (!btn) return;
            sendPrompt(btn.getAttribute('data-asistan-komut'));
        });
    }
})();
