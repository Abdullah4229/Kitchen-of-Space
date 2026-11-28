using System.Collections.Generic;

namespace SpaceKitchen.Localization
{
    /// <summary>
    /// Single source of truth for every player-facing string in the game.
    /// Column order must match the GameLanguage enum: [0] English, [1] Turkish, [2] Portuguese (PT-BR).
    /// Placeholders use standard string.Format syntax ({0}, {1}, ...).
    /// </summary>
    public static class LocalizationTable2D
    {
        public static Dictionary<string, string[]> Build()
        {
            var t = new Dictionary<string, string[]>(220);

            // ---------------------------------------------------------------- Main Menu
            Add(t, "menu.subtitle",
                "Zero-Gravity Cozy Restaurant",
                "Sıfır Yerçekiminde Sıcacık Restoran",
                "Restaurante Aconchegante em Gravidade Zero");
            Add(t, "menu.play",
                "PLAY",
                "OYNA",
                "JOGAR");
            Add(t, "menu.continue",
                "CONTINUE",
                "DEVAM ET",
                "CONTINUAR");
            Add(t, "menu.settings",
                "SETTINGS",
                "AYARLAR",
                "OPÇÕES");
            Add(t, "menu.exit",
                "EXIT",
                "ÇIKIŞ",
                "SAIR");
            Add(t, "menu.main_menu",
                "MAIN MENU",
                "ANA MENÜ",
                "MENU PRINCIPAL");
            Add(t, "menu.how_to_play",
                "HOW TO PLAY",
                "NASIL OYNANIR?",
                "COMO JOGAR");
            Add(t, "menu.version",
                "Version {0}",
                "Sürüm {0}",
                "Versão {0}");
            Add(t, "menu.paused",
                "GAME PAUSED",
                "OYUN DURAKLATILDI",
                "JOGO PAUSADO");

            // ---------------------------------------------------------------- Settings
            Add(t, "settings.title",
                "SETTINGS",
                "AYARLAR",
                "OPÇÕES");
            Add(t, "settings.language",
                "LANGUAGE",
                "DİL",
                "IDIOMA");
            Add(t, "settings.sfx",
                "SOUND EFFECTS",
                "SES EFEKTLERİ",
                "EFEITOS SONOROS");
            Add(t, "settings.music",
                "MUSIC",
                "MÜZİK",
                "MÚSICA");
            Add(t, "settings.on",
                "ON",
                "AÇIK",
                "LIGADO");
            Add(t, "settings.off",
                "OFF",
                "KAPALI",
                "DESLIGADO");
            Add(t, "settings.reset",
                "RESET DATA",
                "VERİLERİ SIFIRLA",
                "ZERAR DADOS");
            Add(t, "settings.instagram",
                "📸 INSTAGRAM",
                "📸 INSTAGRAM",
                "📸 INSTAGRAM");
            Add(t, "settings.youtube",
                "▶ YOUTUBE",
                "▶ YOUTUBE",
                "▶ YOUTUBE");
            Add(t, "settings.back",
                "BACK",
                "GERİ",
                "VOLTAR");
            Add(t, "settings.lang_en",
                "ENGLISH",
                "ENGLISH",
                "ENGLISH");
            Add(t, "settings.lang_tr",
                "TÜRKÇE",
                "TÜRKÇE",
                "TÜRKÇE");
            Add(t, "settings.lang_pt",
                "PORTUGUÊS",
                "PORTUGUÊS",
                "PORTUGUÊS");
            Add(t, "settings.diff1",
                "DIFFICULTY 1",
                "ZORLUK 1",
                "DIFICULDADE 1");
            Add(t, "settings.diff2",
                "DIFFICULTY 2",
                "ZORLUK 2",
                "DIFICULDADE 2");
            Add(t, "settings.diff3",
                "DIFFICULTY 3",
                "ZORLUK 3",
                "DIFICULDADE 3");

            // ---------------------------------------------------------------- Reset Confirmation
            Add(t, "reset.title",
                "RESET ALL PROGRESS?",
                "TÜM İLERLEME SİLİNSİN Mİ?",
                "ZERAR TODO O PROGRESSO?");
            Add(t, "reset.body",
                "Credits, unlocked tables, the hired waiter and the served counter will be deleted.\nThis cannot be undone.",
                "Krediler, açılan masalar, işe alınan garson ve servis sayacı silinecek.\nBu işlem geri alınamaz.",
                "Ouro, mesas desbloqueadas, o garçom contratado e o contador de pratos serão apagados.\nIsso não pode ser desfeito.");
            Add(t, "reset.yes",
                "YES, RESET",
                "EVET, SIFIRLA",
                "SIM, ZERAR");
            Add(t, "reset.no",
                "CANCEL",
                "VAZGEÇ",
                "CANCELAR");
            Add(t, "reset.done",
                "PROGRESS RESET! FRESH START.",
                "İLERLEME SIFIRLANDI! YENİ BAŞLANGIÇ.",
                "PROGRESSO ZERADO! NOVO COMEÇO.");

            // ---------------------------------------------------------------- HUD
            Add(t, "hud.credits",
                "{0}",
                "{0}",
                "{0}");
            Add(t, "hud.ready_served",
                "READY: {0}  |  SERVED: {1}",
                "HAZIR: {0}  |  SERVİS: {1}",
                "PRONTOS: {0}  |  SERVIDOS: {1}");
            Add(t, "hud.room_to_service",
                "Service Room [->]",
                "Salona Git [->]",
                "Salão [->]");
            Add(t, "hud.room_to_kitchen",
                "Kitchen Room [<-]",
                "Mutfağa Dön [<-]",
                "Cozinha [<-]");
            Add(t, "hud.recipe_open",
                "Recipe [◄]",
                "Tarif [◄]",
                "Receitas [◄]");
            Add(t, "hud.recipe_closed",
                "Recipe [►]",
                "Tarif [►]",
                "Receitas [►]");
            Add(t, "hud.hire_waiter_buy",
                "HIRE WAITER ({0}) [BUY!]",
                "GARSON AL ({0}) [AL!]",
                "GARÇOM ({0}) [COMPRAR!]");
            Add(t, "hud.hire_waiter",
                "HIRE WAITER ({0})",
                "GARSON AL ({0})",
                "CONTRATAR GARÇOM ({0})");
            Add(t, "hud.need_cr_waiter",
                "NEED {0} FOR WAITER!",
                "GARSON İÇİN {0} GEREKLİ!",
                "PRECISA DE {0} PARA O GARÇOM!");
            Add(t, "hud.waiter_hired_banner",
                "WAITER HIRED! Reporting: {0} Order(s) waiting!",
                "GARSON İŞE ALINDI! Bekleyen sipariş: {0}",
                "GARÇOM CONTRATADO! {0} pedido(s) aguardando!");
            Add(t, "hud.status_zero",
                "WAITER: 0 ORDERS WAITING",
                "GARSON: BEKLEYEN SİPARİŞ YOK",
                "GARÇOM: 0 PEDIDOS");
            Add(t, "hud.status_urgent",
                "WAITER: {0} ORDER(S)! ({1} URGENT!)",
                "GARSON: {0} SİPARİŞ! ({1} ACİL!)",
                "GARÇOM: {0} PEDIDO(S)! ({1} URGENTE!)");
            Add(t, "hud.status_waiting",
                "WAITER: {0} ORDER(S) WAITING",
                "GARSON: {0} SİPARİŞ BEKLİYOR",
                "GARÇOM: {0} PEDIDO(S) NA FILA");
            Add(t, "hud.new_customer",
                "NEW CUSTOMER SEATED! Go to Service Room to take order!",
                "YENİ MÜŞTERİ OTURDU! Sipariş için salona git!",
                "NOVO CLIENTE NA MESA! Vá ao Salão anotar o pedido!");
            Add(t, "hud.waiter_table_ordered",
                "WAITER: Table {0} ordered {1}!",
                "GARSON: {0}. Masa {1} istedi!",
                "GARÇOM: Mesa {0} pediu {1}!");
            Add(t, "hud.order_taken",
                "ORDER TAKEN: {0}! Check Recipe Book!",
                "SİPARİŞ ALINDI: {0}! Tarif defterine bak!",
                "PEDIDO ANOTADO: {0}! Veja o Livro de Receitas!");
            Add(t, "hud.waiter_hurry",
                "WAITER: Hurry Chef! {0} order(s) waiting!",
                "GARSON: Acele et Şef! {0} sipariş bekliyor!",
                "GARÇOM: Rápido Chef! {0} pedido(s) esperando!");
            Add(t, "hud.customer_left_banner",
                "CUSTOMER LEFT ANGRY!  (-{0})",
                "MÜŞTERİ KIZIP GİTTİ!  (-{0})",
                "CLIENTE SAIU BRAVO!  (-{0})");
            Add(t, "hud.day_timer",
                "DAY {0}  |  {1:00}:{2:00}",
                "GÜN {0}  |  {1:00}:{2:00}",
                "DIA {0}  |  {1:00}:{2:00}");
            Add(t, "hud.day_complete",
                "DAY {0} SHIFT COMPLETE!",
                "{0}. GÜN VARDİYASI BİTTİ!",
                "TURNO DO DIA {0} CONCLUÍDO!");
            Add(t, "hud.day_details",
                "Orders Served:  {0}   |   Missed Customers:  {1}\nOrder Earnings:  +{2}   |   Speed Tips:  +{3}\nGreenhouse Supply:  -{4}   |   Missed Penalty:  -{5}\nNet Shift Profit:  {6}\n\nTOTAL GOLD:  {7}",
                "Servis Edilen:  {0}   |   Kaçan Müşteri:  {1}\nSipariş Kazancı:  +{2}   |   Hız Bahşişi:  +{3}\nSera Tedariki:  -{4}   |   Kaçan Cezası:  -{5}\nNet Vardiya Kârı:  {6}\n\nTOPLAM ALTIN:  {7}",
                "Pedidos Servidos:  {0}   |   Clientes Perdidos:  {1}\nGanhos de Pedidos:  +{2}   |   Gorjetas:  +{3}\nSuprimento da Estufa:  -{4}   |   Multa:  -{5}\nLucro Líquido:  {6}\n\nTOTAL DE OURO:  {7}");
            Add(t, "hud.next_day",
                "START NEXT DAY [->]",
                "SONRAKİ GÜN [->]",
                "PRÓXIMO DIA [->]");

            // ---------------------------------------------------------------- Dishes
            Add(t, "dish.menemen.full",
                "SPACE MENEMEN",
                "UZAY MENEMENİ",
                "MENEMEN ESPACIAL");
            Add(t, "dish.burger.full",
                "COSMIC HAMBURGER",
                "KOZMİK HAMBURGER",
                "HAMBÚRGUER CÓSMICO");
            Add(t, "dish.stew.full",
                "GALACTIC STEW",
                "GALAKTİK GÜVEÇ",
                "ENSOPADO GALÁCTICO");
            Add(t, "dish.menemen.short",
                "MENEMEN",
                "MENEMEN",
                "MENEMEN");
            Add(t, "dish.burger.short",
                "HAMBURGER",
                "HAMBURGER",
                "HAMBÚRGUER");
            Add(t, "dish.stew.short",
                "STEW",
                "GÜVEÇ",
                "ENSOPADO");
            Add(t, "dish.generic",
                "DISH",
                "YEMEK",
                "PRATO");
            Add(t, "dish.recipe",
                "RECIPE",
                "TARİF",
                "RECEITA");

            // ---------------------------------------------------------------- Ingredients (Recipe Notebook)
            Add(t, "ing.tomato",
                "Tomato",
                "Domates",
                "Tomate");
            Add(t, "ing.pepper",
                "Pepper",
                "Biber",
                "Pimentão");
            Add(t, "ing.onion",
                "Onion",
                "Soğan",
                "Cebola");
            Add(t, "ing.egg",
                "Egg",
                "Yumurta",
                "Ovo");
            Add(t, "ing.bun",
                "Bun",
                "Ekmek",
                "Pão");
            Add(t, "ing.meat",
                "Meat",
                "Köfte",
                "Carne");
            Add(t, "ing.potato",
                "Potato",
                "Patates",
                "Batata");

            // ---------------------------------------------------------------- World Station Labels
            Add(t, "station.menemen",
                "MENEMEN",
                "MENEMEN",
                "MENEMEN");
            Add(t, "station.stew",
                "STEW",
                "GÜVEÇ",
                "ENSOPADO");
            Add(t, "station.trash",
                "TRASH",
                "ÇÖP",
                "LIXO");
            Add(t, "station.chop",
                "CHOPPING BOARD",
                "DOĞRAMA TAHTASI",
                "TÁBUA DE CORTE");
            Add(t, "station.burger",
                "HAMBURGER",
                "HAMBURGER",
                "HAMBÚRGUER");
            Add(t, "station.service_box",
                "SERVICE BOX",
                "SERVİS KUTUSU",
                "BALCÃO DE ENTREGA");
            Add(t, "station.order_ready",
                "ORDER READY!",
                "SİPARİŞ HAZIR!",
                "PRATO PRONTO!");

            // ---------------------------------------------------------------- Floating Feedback
            Add(t, "fx.tip",
                "+{0} (+{1} TIP!)",
                "+{0} (+{1} BAHŞİŞ!)",
                "+{0} (+{1} GORJETA!)");
            Add(t, "fx.customer_left",
                "CUSTOMER LEFT! (-{0})",
                "MÜŞTERİ GİTTİ! (-{0})",
                "CLIENTE SAIU! (-{0})");
            Add(t, "fx.need_cr",
                "NEED {0}!",
                "{0} GEREKLİ!",
                "FALTA {0}!");
            Add(t, "fx.table_unlocked",
                "TABLE {0} UNLOCKED!",
                "{0}. MASA AÇILDI!",
                "MESA {0} DESBLOQUEADA!");
            Add(t, "fx.waiter_ask",
                "WAITER: ORDER?",
                "GARSON: SİPARİŞ?",
                "GARÇOM: PEDIDO?");
            Add(t, "fx.thinking",
                "THINKING...",
                "DÜŞÜNÜYOR...",
                "PENSANDO...");
            Add(t, "fx.order_please",
                "{0} PLEASE!",
                "{0} LÜTFEN!",
                "{0}, POR FAVOR!");
            Add(t, "fx.waiting",
                "WAITING...",
                "BEKLİYOR...",
                "ESPERANDO...");
            Add(t, "fx.hurry",
                "HURRY UP!!",
                "ACELE ET!!",
                "RÁPIDO!!");
            Add(t, "fx.waiter_care",
                "WAITER CARE ♥",
                "GARSON İLGİSİ ♥",
                "ATENÇÃO DO GARÇOM ♥");
            Add(t, "fx.nom",
                "NOM NOM!",
                "NAM NAM!",
                "NHAM NHAM!");
            Add(t, "fx.delicious",
                "DELICIOUS! ♥",
                "NEFİS! ♥",
                "DELÍCIA! ♥");
            Add(t, "fx.waiter_hired",
                "WAITER HIRED! (-{0})",
                "GARSON İŞE ALINDI! (-{0})",
                "GARÇOM CONTRATADO! (-{0})");
            Add(t, "fx.at_service",
                "AT YOUR SERVICE!",
                "EMRİNİZDEYİM!",
                "ÀS SUAS ORDENS!");
            Add(t, "fx.progress",
                "+{0}/{1} {2}",
                "+{0}/{1} {2}",
                "+{0}/{1} {2}");
            Add(t, "fx.not_for_burger",
                "NOT FOR HAMBURGER!",
                "HAMBURGERE GİRMEZ!",
                "NÃO VAI NO HAMBÚRGUER!");
            Add(t, "fx.already_added",
                "ALREADY ADDED!",
                "ZATEN EKLENDİ!",
                "JÁ ADICIONADO!");
            Add(t, "fx.dish_ready",
                "{0} READY!",
                "{0} HAZIR!",
                "{0} PRONTO!");
            Add(t, "fx.cooking",
                "COOKING {0}!",
                "{0} PİŞİYOR!",
                "COZINHANDO {0}!");
            Add(t, "fx.wrong_ingredient",
                "WRONG INGREDIENT!",
                "YANLIŞ MALZEME!",
                "INGREDIENTE ERRADO!");
            Add(t, "fx.plus_one_ready",
                "+1 {0} READY!",
                "+1 {0} HAZIR!",
                "+1 {0} PRONTO!");
            Add(t, "fx.sliced",
                "SLICED!",
                "DOĞRANDI!",
                "CORTADO!");

            // ---------------------------------------------------------------- Customer Bubbles & Signs
            Add(t, "bubble.order_tap",
                "ORDER?\n[TAP]",
                "SİPARİŞ?\n[DOKUN]",
                "PEDIDO?\n[TOQUE]");
            Add(t, "bubble.thinking",
                "HMM...\n???",
                "HMM...\n???",
                "HMM...\n???");
            Add(t, "sign.table_buy",
                "TABLE {0}\n[BUY: {1}]",
                "{0}. MASA\n[SATIN AL: {1}]",
                "MESA {0}\n[COMPRAR: {1}]");
            Add(t, "sign.table_locked",
                "TABLE {0}\nLOCKED ({1})",
                "{0}. MASA KİLİTLİ\n({1})",
                "MESA {0}\nBLOQUEADA ({1})");
            Add(t, "sign.decor_buy",
                "✨ DECOR\n[BUY: {0}]",
                "✨ DEKOR\n[AL: {0}]",
                "✨ DECOR\n[COMPRAR: {0}]");
            Add(t, "sign.decor_locked",
                "✨ DECOR\n({0})",
                "✨ DEKOR\n({0})",
                "✨ DECOR\n({0})");
            Add(t, "sign.dish_buy",
                "UNLOCK {0}\n[BUY: {1}]",
                "{0} AÇ\n[SATIN AL: {1}]",
                "ABRIR {0}\n[COMPRAR: {1}]");
            Add(t, "sign.dish_locked",
                "{0} LOCKED\n({1})",
                "{0} KİLİTLİ\n({1})",
                "{0} BLOQUEADO\n({1})");
            Add(t, "hud.dish_locked_short",
                "🔒 {0}",
                "🔒 {0}",
                "🔒 {0}");

            // ---------------------------------------------------------------- Waiter Breakdown, Repair & Ad Buffs
            Add(t, "waiter.counter_ok",
                "⚡ {0}/{1}",
                "⚡ {0}/{1}",
                "⚡ {0}/{1}");
            Add(t, "waiter.counter_broken",
                "⚠️ BROKEN!\n[TAP: {0}]",
                "⚠️ ARIZALI!\n[DOKUN: {0}]",
                "⚠️ QUEBRADO!\n[TOQUE: {0}]");
            Add(t, "hud.waiter_broken_alert",
                "🚨 EMERGENCY: ROBOT WAITER BROKE DOWN! Needs Repair!",
                "🚨 ACİL DURUM: ROBOT GARSON BOZULDU! Tamir Gerekiyor!",
                "🚨 EMERGÊNCIA: GARÇOM ROBÔ QUEBROU! Precisa de Reparo!");
            Add(t, "offer.waiter_title",
                "🔧 TECH SUPPORT UNIT",
                "🔧 TEKNİK DESTEK BİRİMİ",
                "🔧 SUPORTE TÉCNICO");
            Add(t, "offer.waiter_body",
                "Robot battery depleted! Choose how to restore service:",
                "Robotun enerjisi bitti! Servisi nasıl başlatmak istersin?",
                "Bateria do robô acabou! Escolha como restaurar o serviço:");
            Add(t, "offer.repair_cr",
                "REPAIR ({0})",
                "TAMİR ET ({0})",
                "CONSERTAR ({0})");
            Add(t, "offer.repair_ad",
                "⚡ FREE INSTANT REPAIR [WATCH]",
                "⚡ ÜCRETSİZ ANINDA TAMİR [İZLE]",
                "⚡ CONSERTO GRÁTIS [ASSISTIR]");
            Add(t, "offer.capacity_ad",
                "🔋 UPGRADE TO 40 ORDERS [WATCH]",
                "🔋 KAPASİTEYİ 40 SİPARİŞ YAP [İZLE]",
                "🔋 SUBIR PARA 40 PEDIDOS [ASSISTIR]");
            Add(t, "hud.waiter_buff_btn",
                "🔋 40 ORDERS [AD]",
                "🔋 40 KAPASİTE [İZLE]",
                "🔋 40 PEDIDOS [AD]");
            Add(t, "fx.waiter_repaired",
                "WAITER REPAIRED! ⚡",
                "GARSON TAMİR EDİLDİ! ⚡",
                "GARÇOM CONSERTADO! ⚡");
            Add(t, "fx.waiter_upgraded",
                "MAX CAPACITY 40! 🔋",
                "KAPASİTE 40 OLDU! 🔋",
                "CAPACIDADE 40! 🔋");
            Add(t, "fx.dish_unlocked",
                "{0} UNLOCKED!",
                "{0} AÇILDI!",
                "{0} DESBLOQUEADO!");
            Add(t, "fx.decor_bought",
                "TABLE DECOR ADDED!",
                "MASA DEKORU EKLENDİ!",
                "DECORAÇÃO ADICIONADA!");
            Add(t, "fx.greenhouse_supply",
                "-{0}",
                "-{0}",
                "-{0}");

            // ---------------------------------------------------------------- 2x Earnings Ad Reward & Kitchen Monitor
            Add(t, "hud.btn_2x_ad",
                "🔥 2x [WATCH]",
                "🔥 2x [İZLE]",
                "🔥 2x [ASSISTIR]");
            Add(t, "hud.btn_2x_active",
                "🔥 2x ({0}s)",
                "🔥 2x ({0}sn)",
                "🔥 2x ({0}s)");
            Add(t, "hud.banner_2x_active",
                "🔥 2X ({0:00}:{1:00})",
                "🔥 2X ({0:00}:{1:00})",
                "🔥 2X ({0:00}:{1:00})");
            Add(t, "fx.2x_activated",
                "🔥 2X GOLD ACTIVATED!",
                "🔥 2 KAT KAZANÇ BAŞLADI!",
                "🔥 OURO 2X ATIVADO!");
            Add(t, "offer.2x_side_btn",
                "🔥 Want to Earn 2x Gold?",
                "🔥 2x Kazanmak İster misin?",
                "🔥 Quer Ganhar 2x Ouro?");
            Add(t, "offer.2x_modal_title",
                "🔥 2X GOLD EARNINGS OFFER",
                "🔥 2X ALTIN KAZANÇ FIRSATI",
                "🔥 OFERTA DE OURO 2X");
            Add(t, "offer.2x_modal_body",
                "Would you like to watch a short ad and earn 2x gold from all customers (including tips) for {0} seconds?",
                "Kısa bir reklam izleyerek {0} saniye boyunca tüm müşterilerden (bahşişler dahil) 2x altın kazanmak ister misin?",
                "Gostaria de assistir a um anúncio curto e ganhar 2x ouro de todos os clientes (incluindo gorjetas) por {0} segundos?");
            Add(t, "offer.2x_modal_watch",
                "🎬 Watch Ad — Earn 2x From Customers ({0}s)",
                "🎬 Reklam İzle — {0} sn Müşterilerden 2x Kazan",
                "🎬 Assistir Anúncio — Ganhe 2x por {0}s");
            Add(t, "offer.2x_modal_close",
                "CLOSE",
                "KAPAT",
                "FECHAR");
            Add(t, "hud.kbar_locked",
                "T{0}: 🔒",
                "M{0}: 🔒",
                "M{0}: 🔒");
            Add(t, "hud.kbar_empty",
                "T{0}: EMPTY",
                "M{0}: BOŞ",
                "M{0}: VAZIA");
            Add(t, "hud.kbar_order",
                "T{0}: ORDER!",
                "M{0}: SİPARİŞ?",
                "M{0}: PEDIDO?");
            Add(t, "hud.kbar_wait",
                "T{0}: {1}",
                "M{0}: {1}",
                "M{0}: {1}");
            Add(t, "hud.kbar_angry",
                "T{0}: {1} !!",
                "M{0}: {1} !!",
                "M{0}: {1} !!");
            Add(t, "hud.kbar_eating",
                "T{0}: NOM ♥",
                "M{0}: YİYOR ♥",
                "M{0}: COMENDO ♥");

            // ---------------------------------------------------------------- Guide / How To Play Scene
            Add(t, "guide.title",
                "RESTAURANT GUIDE",
                "RESTORAN REHBERİ",
                "GUIA DO RESTAURANTE");
            Add(t, "guide.back_menu",
                "[<-] MENU",
                "[<-] MENÜ",
                "[<-] MENU");
            Add(t, "guide.skip",
                "START GAME [->]",
                "OYUNA GEÇ [->]",
                "INICIAR JOGO [->]");
            Add(t, "guide.next",
                "NEXT [->]",
                "İLERİ [->]",
                "PRÓXIMO [->]");
            Add(t, "guide.prev",
                "[<-] BACK",
                "[<-] GERİ",
                "[<-] VOLTAR");
            Add(t, "guide.finish",
                "LET'S COOK! [->]",
                "MUTFAĞA GEÇ! [->]",
                "VAMOS COZINHAR! [->]");
            Add(t, "guide.step_fmt",
                "STEP {0} / {1}",
                "AŞAMA {0} / {1}",
                "ETAPA {0} / {1}");

            Add(t, "guide.s1_title",
                "1. TOP BUTTONS, RECIPES & TABLE BARS",
                "1. ÜST BUTONLAR, TARİF DEFTERİ & BARLAR",
                "1. BOTÕES, LIVRO DE RECEITAS E BARRAS");
            Add(t, "guide.s1_body",
                "• ★ GOLD COUNTER (Top Left): Shows your current Gold balance.\n\n• GO TO DINING [->] (Top Right): Switches instantly between the Kitchen and the Dining Room.\n\n• RECIPE [◄] & NOTEBOOK: Lists ingredients for Hamburger, Menemen & Stew. Checkmarks (✓) light up as you add items; [1x] shows active customer orders.\n\n• T1–T3 CUSTOMER BARS: Live status of all 3 tables! BLUE = waiting to order; GREEN (+10 Tip) / YELLOW (+5 Tip) / RED (Hurry!) = waiting for food.",
                "• ★ ALTIN SAYACI (Sol Üst): Mevcut altın bakiyeni gösterir.\n\n• SALONA GİT [->] (Sağ Üst): Mutfak ile Servis Salonu arasında anında geçiş yapar.\n\n• TARİF [◄] & TARİF DEFTERİ: Hamburger, Menemen ve Güveç malzemelerini listeler. Tencereye malzeme attıkça tik (✓) yanar; [1x] kaç müşterinin o yemeği beklediğini gösterir.\n\n• M1–M3 MASA BARLARI: Mutfaktayken 3 masanın durumunu gösterir! MAVİ = sipariş sorulmasını bekliyor; YEŞİL (+10 Bahşiş) / SARI (+5 Bahşiş) / KIRMIZI (Acele Et!) = yemek bekliyor.",
                "• ★ CONTADOR DE OURO (Topo Esq.): Mostra seu saldo atual de Ouro.\n\n• IR AO SALÃO [->] (Topo Dir.): Alterna rapidamente entre a Cozinha e o Salão.\n\n• RECEITA [◄] E CADERNO: Lista os ingredientes de Hambúrguer, Menemen e Ensopado. Os vistos (✓) acendem ao adicionar itens; [1x] mostra quantos clientes pediram o prato.\n\n• BARRAS M1–M3: Mostra o status das 3 mesas! AZUL = aguardando pedido; VERDE (+10 Gorjeta) / AMARELO (+5 Gorjeta) / VERMELHO (Rápido!) = aguardando comida.");

            Add(t, "guide.s2_title",
                "2. KITCHEN STATIONS & COOKING",
                "2. MUTFAK İSTASYONLARI & PİŞİRME",
                "2. ESTAÇÕES DA COZINHA E PREPARO");
            Add(t, "guide.s2_body",
                "• GREENHOUSE (Left Dome): Launches needed ingredients into zero-gravity (-2 Gold supply cost per item).\n\n• CUTTING BOARD (Left): Drag raw tomato, pepper, onion, or potato here to slice them.\n\n• COOKING STATIONS: Hamburger Counter starts unlocked. Unlock Menemen Pot (200 Gold) & Stew Clay Pot (600 Gold) as you earn Gold! Green dots under stations show added ingredients.\n\n• SERVICE BOX & TRASH: Drag cooked dishes into the top SERVICE BOX to send them to the Dining Room. Toss extra items into the bottom-right TRASH.",
                "• SERA (Sol Kubbe): İhtiyaç duyulan malzemeleri sıfır yerçekimine fırlatır (malzeme başına -2 Altın tedarik ücreti düşer).\n\n• DOĞRAMA TAHTASI (Sol Orta): Domates, biber, soğan ve patatesi buraya sürükleyerek dilimle.\n\n• PİŞİRME İSTASYONLARI: Hamburger Tezgahı başta açıktır. Altın kazandıkça Menemen (200) ve Güveç (600) kilitlerini aç! İstasyon altındaki yeşil ışıklar eklenen malzeme sayısını gösterir.\n\n• SERVİS KUTUSU & ÇÖP: Pişen yemeği üstteki SERVİS KUTUSU'na sürükleyip salona gönder. Fazla malzemeleri sağ alttaki ÇÖP'e at.",
                "• ESTUFA (Cúpula Esq.): Lança os ingredientes necessários em gravidade zero (-2 de Ouro por item).\n\n• TÁBUA DE CORTE (Esq.): Arraste tomate, pimentão, cebola ou batata para fatiar.\n\n• ESTAÇÕES DE PREPARO: O Balcão de Hambúrguer começa aberto. Desbloqueie a Panela de Menemen (200) e o Ensopado (600) com Ouro! Luzes verdes indicam os itens adicionados.\n\n• BALCÃO DE ENTREGA E LIXO: Arraste o prato pronto para o BALCÃO DE ENTREGA no topo. Jogue itens extras no LIXO no canto inferior direito.");

            Add(t, "guide.s3_title",
                "3. DINING ROOM, TABLES & WAITER",
                "3. SERVİS SALONU, MASALAR & GARSON",
                "3. SALÃO, MESAS E GARÇOM ROBÔ");
            Add(t, "guide.s3_body",
                "• TAKING ORDERS & SERVING: Tap a seated alien to ask their order. When their thought bubble shows the dish, drag the cooked plate from the counter to the customer! (If patience runs out, they leave angry with a -15 Gold penalty).\n\n• UNLOCKING TABLES & PLANET 2: Unlock Table 2 (200 Gold) and Table 3 (400 Gold) in order, plus the 2nd Planet Portal (700 Gold). Each new table adds +5s to customer green patience time!\n\n• ROBOT WAITER & 13/20 COUNTER: Hire for 300 Gold. Automatically takes orders (+12s customer patience!) and serves dishes! The counter above its head shows remaining deliveries before it needs repair (150 Gold).",
                "• SİPARİŞ ALMA & SERVİS: Oturan uzaylıya dokunarak siparişini sor. Düşünme balonunda istediği yemek çıkınca hazır tabağı sürükleyip müşteriye bırak! (Sabır barı biterse müşteri kızıp gider ve -15 Altın ceza kesilir).\n\n• YENİ MASALAR & 2. GEZEGEN: Sırasıyla 2. Masa (200) ve 3. Masa (400) altınla açılır; tüm şartlar tamamlanınca 2. Gezegen Kapısı (700 Altın) açılır. Açılan her yeni masa yeşil bekleme süresine +5 sn ekler!\n\n• ROBOT GARSON & 13/20 SAYACI: 300 Altınla işe alınır; otomatik sipariş alır (+12 sn ek sabır süresi!) ve yemekleri servis eder. Başının üstündeki sayaç bozulmaya kalan servis sayısını gösterir (150 Altınla tamir edilir).",
                "• PEDIDOS E ENTREGA: Toque no alienígena sentado para anotar o pedido. Quando o balão mostrar o prato, arraste a comida pronta até o cliente! (Se a paciência acabar, ele sai irritado com multa de -15 de Ouro).\n\n• NOVAS MESAS E 2º PLANETA: Desbloqueie a Mesa 2 (200) e Mesa 3 (400) em ordem, além do Portal do 2º Planeta (700 de Ouro). Cada nova mesa adiciona +5s ao tempo verde dos clientes!\n\n• GARÇOM ROBÔ E CONTADOR 13/20: Contrate por 300 de Ouro. Anota pedidos (+12s de paciência!) e serve pratos sozinho! O contador acima dele mostra quantas entregas restam antes de precisar de reparo (150 de Ouro).");

            Add(t, "guide.s4_title",
                "4. SETTINGS, LANGUAGE & SOCIAL",
                "4. AYARLAR, DİL SEÇİMİ & SOSYAL MEDYA",
                "4. CONFIGURAÇÕES, IDIOMA E REDES");
            Add(t, "guide.s4_body",
                "• ⚙ SETTINGS BUTTON (Top Center): Pauses the game anytime so you can adjust options without losing customer patience.\n\n• LANGUAGE SELECTION: Instantly switch all game texts and menus between ENGLISH, TÜRKÇE, and PORTUGUÊS.\n\n• SOUND EFFECTS & MUSIC: Toggle kitchen sound effects and background music ON or OFF with a single tap.\n\n• MAIN MENU & SOCIAL CHANNELS: Return to the Main Menu anytime, or tap the INSTAGRAM and YOUTUBE buttons to follow our official pages!",
                "• ⚙ AYARLAR BUTONU (Üst Orta): Oyunu istediğin an duraklatır; müşterilerin bekleme süresi akmadan ayarları değiştirebilirsin.\n\n• DİL SEÇİMİ: Oyundaki tüm metinleri ve menüleri anında ENGLISH, TÜRKÇE veya PORTUGUÊS olarak değiştirebilirsin.\n\n• SES EFEKTLERİ & MÜZİK: Mutfak ses efektlerini ve arka plan müziğini tek dokunuşla AÇIK / KAPALI yapabilirsin.\n\n• ANA MENÜ & SOSYAL MEDYA: İstediğin zaman Ana Menüye dönebilir veya INSTAGRAM ve YOUTUBE butonlarıyla resmi sayfalarımızı takip edebilirsin!",
                "• ⚙ BOTÃO DE CONFIGURAÇÕES (Topo Centro): Pausa o jogo a qualquer momento sem gastar a paciência dos clientes.\n\n• SELEÇÃO DE IDIOMA: Altere todos os textos e menus instantaneamente entre ENGLISH, TÜRKÇE e PORTUGUÊS.\n\n• EFEITOS SONOROS E MÚSICA: Ative ou desative os sons da cozinha e a música de fundo com um toque.\n\n• MENU PRINCIPAL E REDES SOCIAIS: Volte ao Menu Principal quando quiser ou toque nos botões do INSTAGRAM e YOUTUBE para seguir nossas páginas!");

            // ---------------------------------------------------------------- Quests & Achievements
            Add(t, "hud.quests_btn",
                "🏆 QUESTS",
                "🏆 GÖREVLER",
                "🏆 MISSÕES");
            Add(t, "quest.modal_title",
                "🏆 COSMIC QUESTS & ACHIEVEMENTS",
                "🏆 KOZMİK GÖREVLER & BAŞARIMLAR",
                "🏆 MISSÕES E CONQUISTAS");
            Add(t, "quest.modal_subtitle",
                "Completed Tiers: {0} / {1}   •   Instant Gold Rewards!",
                "Tamamlanan Aşama: {0} / {1}   •   Anında Altın Ödüllü!",
                "Etapas Concluídas: {0} / {1}   •   Recompensas Instantâneas!");
            Add(t, "quest.done_label",
                "COMPLETED ✓",
                "TAMAMLANDI ✓",
                "CONCLUÍDO ✓");
            Add(t, "quest.reward_fmt",
                "+{0} XP",
                "+{0} XP",
                "+{0} XP");
            Add(t, "quest.banner_complete",
                "🏆 QUEST COMPLETE: {0} (+{1} XP!)",
                "🏆 GÖREV TAMAMLANDI: {0} (+{1} XP!)",
                "🏆 MISSÃO CONCLUÍDA: {0} (+{1} XP!)");
            Add(t, "quest.fx_complete",
                "🏆 +{0} XP!",
                "🏆 +{0} XP!",
                "🏆 +{0} XP!");
            Add(t, "quest.t0.title",
                "GALACTIC CHEF",
                "GALAKTİK ŞEF",
                "CHEF GALÁCTICO");
            Add(t, "quest.t1.title",
                "LASER KNIFE",
                "LAZER BIÇAĞI",
                "FACA LASER");
            Add(t, "quest.t2.title",
                "HOT STOVE",
                "SICAK OCAK",
                "FOGÃO QUENTE");
            Add(t, "quest.t3.title",
                "LIGHTNING SERVICE",
                "YILDIRIM SERVİS",
                "SERVIÇO RELÂMPAGO");
            Add(t, "quest.t4.title",
                "RESTAURANT EXPANSION",
                "RESTORAN BÜYÜTME",
                "EXPANSÃO DO SALÃO");
            Add(t, "quest.t5.title",
                "KITCHEN UPGRADES",
                "MUTFAK GELİŞİMİ",
                "MELHORIAS DA COZINHA");
            Add(t, "quest.t0.desc",
                "Serve {0} Dishes",
                "{0} Sipariş Servis Et",
                "Sirva {0} Pratos");
            Add(t, "quest.t1.desc",
                "Slice {0} Ingredients",
                "{0} Malzeme Doğra",
                "Corte {0} Ingredientes");
            Add(t, "quest.t2.desc",
                "Cook {0} Dishes",
                "{0} Yemek Pişir",
                "Cozinhe {0} Pratos");
            Add(t, "quest.t3.desc",
                "Earn {0} Speed Tips",
                "{0} Kez Hız Bahşişi Al",
                "Ganhe {0} Gorjetas Rápidas");
            Add(t, "quest.t4.desc",
                "Unlock Table {0}",
                "{0}. Masayı Aç",
                "Desbloqueie a Mesa {0}");
            Add(t, "quest.t4.s2_planet",
                "Unlock 2nd Planet (Sweet Planet)",
                "2. Gezegeni (Tatlı Gezegeni) Aç",
                "Desbloqueie o 2º Planeta (Doces)");
            Add(t, "quest.t5.s0",
                "Hire the Robot Waiter",
                "Robot Garsonu İşe Al",
                "Contrate o Garçom Robô");
            Add(t, "quest.t5.s1",
                "Unlock Space Menemen Pot",
                "Menemen Ocağını Aç",
                "Desbloqueie o Menemen");
            Add(t, "quest.t5.s2",
                "Unlock Galactic Stew Pot",
                "Güveç Ocağını Aç",
                "Desbloqueie o Ensopado");

            // ---------------------------------------------------------------- Streamlined 4 Major Quest Tracks (12 Milestones)
            Add(t, "quest.m0.title",
                "GALACTIC SERVICE",
                "GALAKTİK SERVİS",
                "SERVIÇO GALÁCTICO");
            Add(t, "quest.m1.title",
                "MASTER STOVE",
                "USTA OCAK",
                "FOGÃO MESTRE");
            Add(t, "quest.m2.title",
                "LIGHTNING CHEF",
                "YILDIRIM ŞEF",
                "CHEF RELÂMPAGO");
            Add(t, "quest.m3.title",
                "GALACTIC EMPIRE",
                "GALAKTİK İMPARATORLUK",
                "IMPÉRIO GALÁCTICO");
            Add(t, "quest.m0.desc",
                "Serve {0} Customer Orders",
                "{0} Müşteri Siparişi Servis Et",
                "Sirva {0} Pedidos");
            Add(t, "quest.m1.desc",
                "Cook {0} Hot Dishes",
                "{0} Sıcak Yemek Pişir",
                "Cozinhe {0} Pratos");
            Add(t, "quest.m2.desc",
                "Earn {0} Green-Bar Speed Tips",
                "{0} Kez Yeşil Bar Hız Bahşişi Al",
                "Ganhe {0} Gorjetas Rápidas");
            Add(t, "quest.m3.s0",
                "Unlock All 3 Tables & Hire Waiter",
                "3 Masayı Aç ve Garsonu İşe Al",
                "Abra as 3 Mesas e Contrate o Garçom");
            Add(t, "quest.m3.s1",
                "Unlock Both Menemen & Stew Pots",
                "Menemen ve Güveç Ocaklarını Aç",
                "Desbloqueie Menemen e Ensopado");
            Add(t, "quest.m3.s2",
                "Unlock 2nd Planet (Sweet Planet)",
                "2. Gezegeni (Tatlı Gezegeni) Aç",
                "Desbloqueie o 2º Planeta (Doces)");

            // Manual Rank-Up Approval, Rate Us Button & Twice-Weekly Notifications
            Add(t, "rank.banner_ready",
                "⭐ RANK UP READY: {0}! Open Quests to Approve!",
                "⭐ RÜTBE HAZIR: {0}! Onaylamak için Görevler'i Aç!",
                "⭐ PATENTE PRONTA: {0}! Abra Missões para Aprovar!");
            Add(t, "rank.approve_btn_ready",
                "⭐ APPROVE RANK {0} (+{1}% SPEED!)",
                "⭐ RÜTBE {0} ONAYLA (+%{1} HIZ!)",
                "⭐ APROVAR PATENTE {0} (+{1}% VEL.!)");
            Add(t, "rank.approve_btn_progress",
                "NEXT R{0}: +{1}% SPEED",
                "RÜTBE {0}: +%{1} HIZ",
                "PATENTE {0}: +{1}% VEL.");
            Add(t, "rank.xp_bar_fmt",
                "XP: {0} / {1}",
                "XP: {0} / {1}",
                "XP: {0} / {1}");
            Add(t, "rank.approve_btn_max",
                "MAX RANK ACHIEVED ✓",
                "MAKSİMUM RÜTBE ✓",
                "PATENTE MÁXIMA ✓");
            Add(t, "hud.rate_us_btn",
                "⭐ RATE US ON PLAY STORE",
                "⭐ BİZİ PUANLAYIN",
                "⭐ AVALIE-NOS NA LOJA");
            Add(t, "notif.wed_title",
                "👨‍🍳 Galactic Kitchen Needs Its Chef!",
                "👨‍🍳 Uzay Mutfağının Şefe İhtiyacı Var!",
                "👨‍🍳 A Cozinha Espacial Precisa do Chef!");
            Add(t, "notif.wed_body",
                "Wednesday rush has started! Serve hungry aliens and climb the Galactic Leaderboard!",
                "Çarşamba yoğunluğu başladı! Acıkan uzaylıları doyur ve Liderlik Tablosunda yüksel!",
                "O movimento de quarta começou! Sirva os alienígenas e suba no Ranking Galáctico!");
            Add(t, "notif.sun_title",
                "🪐 Sunday Feast in Kitchen of Space!",
                "🪐 Kitchen of Space'te Pazar Ziyafeti!",
                "🪐 Banquete de Domingo no Kitchen of Space!");
            Add(t, "notif.sun_body",
                "Your zero-gravity restaurant is full! Check your Chef Rank on the Leaderboard and collect Gold!",
                "Sıfır yerçekimli restoranın doldu taştı! Liderlik Tablosundaki sıranı yükselt ve altınlarını topla!",
                "Seu restaurante em gravidade zero está cheio! Suba sua posição no Ranking e colete seu Ouro!");

            // Intro cinematics & Google Play Games Services
            Add(t, "quest.claim_fmt",
                "CLAIM +{0} XP",
                "AL +{0} XP",
                "PEGAR +{0} XP");
            Add(t, "quest.banner_ready",
                "QUEST READY: {0} (+{1} XP!)",
                "GÖREV TAMAM: {0} (+{1} XP AL!)",
                "MISSÃO PRONTA: {0} (+{1} XP!)");
            Add(t, "intro.skip",
                "SKIP >>",
                "ATLA >>",
                "PULAR >>");
            Add(t, "gpgs.connect_btn",
                "CONNECT PLAY GAMES",
                "GOOGLE PLAY BAĞLA",
                "CONECTAR PLAY GAMES");
            Add(t, "gpgs.connecting_btn",
                "CONNECTING...",
                "BAĞLANIYOR...",
                "CONECTANDO...");
            Add(t, "gpgs.connected_btn",
                "✓ CLOUD SYNCED",
                "✓ BULUT BAĞLI",
                "✓ NUVEM CONECTADA");
            Add(t, "gpgs.achievements_btn",
                "PLAY ACHIEVEMENTS",
                "PLAY BAŞARIMLARI",
                "CONQUISTAS PLAY");
            Add(t, "gpgs.toast_connected",
                "Play Games connected & progress synced!",
                "Google Play Games bağlandı ve ilerleme kaydedildi!",
                "Play Games conectado e progresso salvo!");
            Add(t, "gpgs.toast_synced",
                "Cloud progress & achievements synced!",
                "Bulut kaydı ve başarımlar eşitlendi!",
                "Progresso na nuvem e conquistas sincronizados!");
            Add(t, "gpgs.toast_connect_failed",
                "Google Play Games sign-in could not be completed.",
                "Google Play Games bağlantısı tamamlanamadı.",
                "Não foi possível entrar no Google Play Games.");

            // Internet Connection Requirement (Section 1.3)
            Add(t, "net.required_title",
                "INTERNET CONNECTION REQUIRED",
                "İNTERNET BAĞLANTISI GEREKLİ",
                "CONEXÃO COM A INTERNET NECESSÁRIA");
            Add(t, "net.required_body",
                "An active internet connection is required to play Kitchen of Space.\nPlease check your Wi-Fi or mobile data and try again.",
                "Kitchen of Space oynamak için aktif bir internet bağlantısı gereklidir.\nLütfen Wi-Fi veya mobil verinizi kontrol edip tekrar deneyin.",
                "É necessária uma conexão ativa com a internet para jogar Kitchen of Space.\nVerifique seu Wi-Fi ou dados móveis e tente novamente.");
            Add(t, "net.retry_btn",
                "TRY AGAIN",
                "TEKRAR DENE",
                "TENTAR NOVAMENTE");
            Add(t, "net.still_offline",
                "Still offline! Please enable Wi-Fi or Mobile Data.",
                "Hâlâ bağlantı yok! Lütfen Wi-Fi veya Mobil Veriyi açın.",
                "Ainda sem conexão! Ative o Wi-Fi ou os Dados Móveis.");

            // Chef Experience (XP), Ranks, Cooking Speed Bonus, Leaderboard & Planet 2 Portal (Section 2.2 & 2.3)
            Add(t, "rank.title_1",
                "Space Trainee",
                "Stajyer Uzay Aşçısı",
                "Aprendiz Espacial");
            Add(t, "rank.title_2",
                "Orbital Cook",
                "Yörünge Ustası",
                "Cozinheiro Orbital");
            Add(t, "rank.title_3",
                "Nebula Chef",
                "Nebula Şefi",
                "Chef da Nebulosa");
            Add(t, "rank.title_4",
                "Galactic Head Chef",
                "Galaksi Başşefi",
                "Chef-Chefe Galáctico");
            Add(t, "rank.title_5",
                "Star Master",
                "Yıldız Üstadı",
                "Mestre Estelar");
            Add(t, "rank.title_6",
                "Cosmic Grandmaster",
                "Kozmik Büyükusta",
                "Grão-Mestre Cósmico");
            Add(t, "rank.title_7",
                "Celestial Legend",
                "Galaktik Efsane",
                "Lenda Celestial");
            Add(t, "rank.fx_up",
                "⭐ RANK {0}! (+{1}% COOK SPEED!)",
                "⭐ RÜTBE {0}! (+%{1} PİŞİRME HIZI!)",
                "⭐ PATENTE {0}! (+{1}% VELOCIDADE!)");
            Add(t, "rank.banner_up",
                "⭐ RANK UP: {0}! Stoves now cook +{1}% faster!",
                "⭐ RÜTBE ATLADIN: {0}! Ocaklar artık +%{1} daha hızlı pişiriyor!",
                "⭐ SUBIU DE PATENTE: {0}! Fogões +{1}% mais rápidos!");
            Add(t, "rank.modal_summary",
                "⭐ R{0} {1} ({2} XP | +{3}% Cook Speed | Next: {4} XP)  •  🪐 Planet 2: {5}/3 Reqs",
                "⭐ R{0} {1} ({2} XP | +%{3} Pişirme Hızı | Sonraki: {4} XP)  •  🪐 2. Gezegen: {5}/3 Şart",
                "⭐ P{0} {1} ({2} XP | +{3}% Velocidade | Próx: {4} XP)  •  🪐 Planeta 2: {5}/3 Reqs");
            Add(t, "rank.modal_summary_max",
                "⭐ R{0} {1} ({2} XP | +{3}% MAX Cook Speed!)  •  🪐 Planet 2: {4}/3 Reqs",
                "⭐ R{0} {1} ({2} XP | +%{3} MAKS Pişirme Hızı!)  •  🪐 2. Gezegen: {4}/3 Şart",
                "⭐ P{0} {1} ({2} XP | +{3}% Velocidade MÁX!)  •  🪐 Planeta 2: {4}/3 Reqs");
            Add(t, "gpgs.connect_bonus_btn",
                "🎁 CONNECT PLAY (+{0} GOLD!)",
                "🎁 PLAY BAĞLA (+{0} ALTIN!)",
                "🎁 CONECTAR PLAY (+{0} OURO!)");
            Add(t, "gpgs.leaderboard_btn",
                "🏅 RANK LEADERBOARD",
                "🏅 RÜTBE SKOR TABLOSU",
                "🏅 PLACAR DE PATENTES");
            Add(t, "gpgs.bonus_first_connect",
                "🎁 Play Games Connected! +{0} Gold & +25 XP Welcome Bonus!",
                "🎁 Play Games Bağlandı! +{0} Altın & +25 XP Hoş Geldin Ödülü!",
                "🎁 Play Games Conectado! Bônus de +{0} Ouro e +25 XP!");
            Add(t, "gpgs.bonus_daily_sync",
                "🏅 Daily Leaderboard Sync Bonus: +{0} Gold & +{1} XP!",
                "🏅 Günlük Skor Tablosu Bonusu: +{0} Altın & +{1} XP!",
                "🏅 Bônus Diário do Placar: +{0} Ouro e +{1} XP!");
            Add(t, "planet.portal_locked",
                "🪐 2nd PLANET\n({0} GOLD)",
                "🪐 2. GEZEGEN\n({0} ALTIN)",
                "🪐 2º PLANETA\n({0} OURO)");
            Add(t, "planet.portal_buy",
                "🪐 UNLOCK PLANET 2!\n[TAP: {0}]",
                "🪐 2. GEZEGENİ AÇ!\n[DOKUN: {0}]",
                "🪐 ABRIR PLANETA 2!\n[TOQUE: {0}]");
            Add(t, "planet.portal_reqs_short",
                "Tables:{0}/3 Waiter:{1} Dishes:{2}/3",
                "Masa:{0}/3 Garson:{1} Yemek:{2}/3",
                "Mesas:{0}/3 Garçom:{1} Pratos:{2}/3");
            Add(t, "planet.need_reqs",
                "Planet 2 Requires: Tables {0}/3 | Waiter {1} | Dishes {2}/3 + 700 Gold!",
                "2. Gezegen Şartı: Masa {0}/3 | Garson {1} | Yemek {2}/3 + 700 Altın!",
                "Planeta 2 Requer: Mesas {0}/3 | Garçom {1} | Pratos {2}/3 + 700 Ouro!");
            Add(t, "planet.travel_to_2",
                "🪐 SWEET PLANET\n[TAP TO TRAVEL]",
                "🪐 TATLI GEZEGENİ\n[GEÇİŞ YAP]",
                "🪐 PLANETA DOCE\n[VIAJAR]");
            Add(t, "planet.travel_to_1",
                "🪐 MAIN PLANET\n[TAP TO TRAVEL]",
                "🪐 1. GEZEGEN\n[GEÇİŞ YAP]",
                "🪐 1º PLANETA\n[VIAJAR]");
            Add(t, "planet.current_1",
                "Active: Planet 1 Restaurant",
                "Aktif: 1. Gezegen Restoranı",
                "Ativo: Restaurante Planeta 1");
            Add(t, "planet.current_2",
                "Active: Planet 2 (Sweet Planet)",
                "Aktif: 2. Gezegen (Tatlı Restoranı)",
                "Ativo: Planeta 2 (Restaurante Doce)");
            Add(t, "planet.arrived_1",
                "🪐 Arrived at Planet 1 Main Restaurant!",
                "🪐 1. Gezegen Ana Restoranına Geçildi!",
                "🪐 Chegou ao Restaurante do Planeta 1!");
            Add(t, "planet.arrived_2",
                "🪐 Welcome to Planet 2: Galactic Sweet Restaurant!",
                "🪐 2. Gezegen: Galaktik Tatlı Restoranına Hoş Geldin!",
                "🪐 Bem-vindo ao Planeta 2: Restaurante de Doces!");

            // Real Google Play Games Leaderboard
            Add(t, "lb.open_btn",
                "🏅 REAL LEADERBOARD",
                "🏅 LİDERLİK TABLOSU",
                "🏅 CLASSIFICAÇÃO");
            Add(t, "lb.editor_sim_notice",
                "🏅 Real Google Play Leaderboard opens on Android devices once Play Games is connected!",
                "🏅 Gerçek Google Play Liderlik Tablosu telefonda Google Play Games ile açılır!",
                "🏅 O Ranking Real do Google Play abre no celular conectado ao Play Games!");
            Add(t, "gpgs.toast_signin_status_fmt",
                "Play Games could not sign in ({0}). Check Play Console SHA-1 & Tester settings.",
                "Google Play Games bağlanamadı ({0}). Play Console SHA-1 ve Test Kullanıcısı ayarını kontrol edin.",
                "Não foi possível conectar ao Play Games ({0}). Verifique o SHA-1 no Play Console.");

            // ---------------------------------------------------------------- Planet 2 (Sweet Planet) Space Desserts & Ingredients
            Add(t, "dish.waffle.full",
                "COSMIC WAFFLE",
                "KOZMİK WAFFLE",
                "WAFFLE CÓSMICO");
            Add(t, "dish.souffle.full",
                "GALACTIC SOUFFLÉ",
                "GALAKTİK SUFLE",
                "SUFLÊ GALÁCTICO");
            Add(t, "dish.sundae.full",
                "STAR SUNDAE",
                "YILDIZ DONDURMA KUPASI",
                "SUNDAE ESTELAR");
            Add(t, "dish.waffle.short",
                "WAFFLE",
                "WAFFLE",
                "WAFFLE");
            Add(t, "dish.souffle.short",
                "SOUFFLÉ",
                "SUFLE",
                "SUFLÊ");
            Add(t, "dish.sundae.short",
                "SUNDAE",
                "DONDURMA",
                "SUNDAE");
            Add(t, "ing.strawberry",
                "Strawberry",
                "Çilek",
                "Morango");
            Add(t, "ing.banana",
                "Banana",
                "Muz",
                "Banana");
            Add(t, "ing.cocoa",
                "Cocoa",
                "Kakao",
                "Cacau");
            Add(t, "ing.batter",
                "Batter",
                "Hamur",
                "Massa");
            Add(t, "ing.starcream",
                "Cream",
                "Krema",
                "Creme");
            Add(t, "station.waffle",
                "WAFFLE",
                "WAFFLE",
                "WAFFLE");
            Add(t, "station.souffle",
                "SOUFFLÉ",
                "SUFLE",
                "SUFLÊ");
            Add(t, "station.sundae",
                "SUNDAE",
                "DONDURMA",
                "SUNDAE");
            Add(t, "station.sweet_chop",
                "PASTRY BOARD",
                "TATLI TAHTASI",
                "TÁBUA DOCE");
            Add(t, "fx.not_for_waffle",
                "NOT FOR WAFFLE!",
                "WAFFLE'A GİRMEZ!",
                "NÃO VAI NO WAFFLE!");

            // ---------------------------------------------------------------- Online Co-op & 1v1 Live Duel Hub + HUD
            Add(t, "menu.online_btn",
                "ONLINE",
                "ONLINE",
                "ONLINE");
            Add(t, "online.hub_title",
                "🌐 GALACTIC ONLINE ARENA",
                "🌐 GALAKTİK ONLINE MERKEZİ",
                "🌐 ARENA ONLINE GALÁCTICA");
            Add(t, "online.hub_subtitle",
                "Cook together in 2-Player Co-op or race in a 90s 1v1 Chef Duel!",
                "2 Kişilik Co-op ile birlikte yönet ya da 90 sn 1v1 Düelloda yarış!",
                "Cozinhe em Co-op de 2 Jogadores ou dispute um Duelo 1v1 de 90s!");
            Add(t, "online.tab_coop",
                "🤝 2P CO-OP KITCHEN",
                "🤝 2 KİŞİLİK CO-OP",
                "🤝 CO-OP 2 JOGADORES");
            Add(t, "online.tab_duel",
                "⚔️ 1v1 LIVE DUEL (90s)",
                "⚔️ 1v1 AŞÇILIK DÜELLOSU",
                "⚔️ DUELO 1v1 AO VIVO");
            Add(t, "online.coop_desc",
                "Manage the SAME space restaurant together! Share Gold & Chef XP as one chops & cooks while the other serves aliens!",
                "Arkadaşınla AYNI restoranı birlikte yönetin! Biri mutfakta pişirirken diğeri salonda servis yapsın; kazanılan Altın & XP ikinize de yazılsın!",
                "Administrem o MESMO restaurante juntos! Dividam Ouro e XP enquanto um cozinha e o outro serve!");
            Add(t, "online.duel_desc",
                "90-second live head-to-head race against the exact same customer orders! Winner earns +60 Gold & +50 XP Victory Prize!",
                "Aynı müşteri siparişlerine karşı 90 saniye canlı düello! Kazanan şef +60 Altın & +50 XP Zafer Ödülü alır!",
                "Corrida ao vivo de 90 segundos com os mesmos pedidos! O vencedor ganha +60 Ouro e +50 XP!");
            Add(t, "online.planet_select_1",
                "🪐 Planet 1: Main Kitchen",
                "🪐 1. Gezegen: Ana Mutfak",
                "🪐 Planeta 1: Cozinha Principal");
            Add(t, "online.planet_select_2",
                "🍓 Planet 2: Sweet Kitchen",
                "🍓 2. Gezegen: Tatlı Mutfağı",
                "🍓 Planeta 2: Cozinha Doce");
            Add(t, "online.planet2_locked_hint",
                "🔒 Unlock Planet 2 in Singleplayer first to host on Sweet Planet!",
                "🔒 Tatlı Gezegeninde oda kurmak için önce Tek Oyunculuda 2. Gezegeni aç!",
                "🔒 Desbloqueie o Planeta 2 no modo solo primeiro!");
            Add(t, "online.btn_quick_match",
                "⚡ FIND MATCH",
                "⚡ OYUN BUL",
                "⚡ BUSCAR PARTIDA");
            Add(t, "online.btn_create_room",
                "➕ CREATE ROOM",
                "➕ ODA KUR",
                "➕ CRIAR SALA");
            Add(t, "online.btn_join_code",
                "🔑 JOIN",
                "🔑 KATIL",
                "🔑 ENTRAR");
            Add(t, "online.code_placeholder",
                "ENTER CODE...",
                "ODA KODU...",
                "CÓDIGO...");
            Add(t, "online.room_code_fmt",
                "CODE: {0}",
                "ODA KODUN: {0}",
                "CÓDIGO: {0}");
            Add(t, "online.status_idle",
                "Pick Find Match or Create/Join a Room with a friend.",
                "Oyun Bul'a bas veya arkadaşınla Oda Kur / Koda Katıl.",
                "Escolha Buscar Partida ou Criar/Entrar em uma Sala.");
            Add(t, "online.status_connecting",
                "Connecting to Galactic Relay servers...",
                "Galaktik Relay sunucusuna bağlanılıyor...",
                "Conectando aos servidores Relay...");
            Add(t, "online.status_waiting_partner",
                "Room Ready! Code: {0} — Waiting for 2nd Chef ({1}/2)...",
                "Oda Hazır! Kod: {0} — 2. Şef Bekleniyor ({1}/2)...",
                "Sala Pronta! Código: {0} — Aguardando 2º Chef ({1}/2)...");
            Add(t, "online.status_searching",
                "Searching open lobbies...",
                "Açık odalar aranıyor...",
                "Procurando salas abertas...");
            Add(t, "online.status_matched",
                "Chef Connected! Launching match...",
                "Şef Bağlandı! Mutfak başlatılıyor...",
                "Chef Conectado! Iniciando partida...");
            Add(t, "online.status_invalid_code",
                "Please enter a valid 6-character Room Code!",
                "Lütfen geçerli bir 6 haneli Oda Kodu girin!",
                "Digite um código válido de 6 caracteres!");
            Add(t, "online.status_error_fmt",
                "Connection note: {0}",
                "Bağlantı bilgisi: {0}",
                "Aviso de conexão: {0}");
            Add(t, "online.btn_cancel_wait",
                "LEAVE LOBBY",
                "ODADAN AYRIL",
                "SAIR DA SALA");
            Add(t, "online.btn_close",
                "CLOSE",
                "KAPAT",
                "FECHAR");
            Add(t, "online.hud_coop_fmt",
                "🤝 CO-OP ({0}) • Partner: {1}",
                "🤝 CO-OP ({0}) • Arkadaş: {1}",
                "🤝 CO-OP ({0}) • Parceiro: {1}");
            Add(t, "online.room_kitchen",
                "Kitchen",
                "Mutfakta",
                "Cozinha");
            Add(t, "online.room_dining",
                "Service Room",
                "Salonda",
                "Salão");
            Add(t, "online.hud_duel_fmt",
                "⚔️ {0:00}:{1:00}  |  YOU: {2} ★  vs  RIVAL: {3} ★",
                "⚔️ {0:00}:{1:00}  |  SEN: {2} ★  vs  RAKİP: {3} ★",
                "⚔️ {0:00}:{1:00}  |  VOCÊ: {2} ★  vs  RIVAL: {3} ★");
            Add(t, "online.duel_win_title",
                "🏆 DUEL VICTORY!",
                "🏆 DÜELLO ZAFERİ!",
                "🏆 VITÓRIA NO DUELO!");
            Add(t, "online.duel_lose_title",
                "⚔️ DUEL FINISHED!",
                "⚔️ DÜELLO TAMAMLANDI!",
                "⚔️ DUELO ENCERRADO!");
            Add(t, "online.duel_draw_title",
                "🤝 GALACTIC DRAW!",
                "🤝 DOSTLUK KAZANDI (BERABERE)!",
                "🤝 EMPATE GALÁCTICO!");
            Add(t, "online.duel_result_body",
                "YOU: {0} ★   vs   RIVAL: {1} ★\n\n{2}",
                "SENİN SKORUN: {0} ★   vs   RAKİP SKORU: {1} ★\n\n{2}",
                "SEU PLACAR: {0} ★   vs   RIVAL: {1} ★\n\n{2}");
            Add(t, "online.duel_prize_win",
                "🎁 Victory Reward Awarded: +60 Gold & +50 Chef XP!",
                "🎁 Zafer Ödülü Kazanıldı: +60 Altın & +50 Şef XP!",
                "🎁 Prêmio de Vitória: +60 Ouro e +50 XP!");
            Add(t, "online.duel_prize_consolation",
                "🎁 Match Participation Bonus: +20 Chef XP!",
                "🎁 Düello Katılım Ödülü: +20 Şef XP!",
                "🎁 Bônus de Participação: +20 XP!");
            Add(t, "online.duel_return_menu",
                "BACK TO MAIN MENU",
                "ANA MENÜYE DÖN",
                "VOLTAR AO MENU");

            return t;
        }

        private static void Add(Dictionary<string, string[]> t, string key, string english, string turkish, string portuguese)
        {
            t[key] = new[] { english, turkish, portuguese };
        }
    }
}
