(() => {
    "use strict";

    const contenedor = document.getElementById("mapa-mundo");
    const datosElemento = document.getElementById("mimundo-datos");

    if (!contenedor || !datosElemento) return;

    const estado = document.getElementById("mm-estado");
    const selector = document.getElementById("mm-pais");
    const seleccion = document.getElementById("mm-seleccion");
    const formulario = document.getElementById("mm-formulario");
    const marcar = document.getElementById("mm-marcar");
    const quitar = document.getElementById("mm-quitar");

    let mapa = null;
    let indicador = null;
    let datos;

    try {
        datos = JSON.parse(datosElemento.textContent);

        if (!Array.isArray(datos.paises)) {
            throw new Error("Datos inválidos");
        }
    } catch {
        estado.textContent =
            "No se pudieron interpretar los datos del mapa.";

        return;
    }

    const porCodigo = new Map(
        datos.paises.map(p => [p.codigo, p])
    );

    const porNumero = new Map(
        datos.paises.map(p => [Number(p.codigoNumerico), p])
    );

    // Crea contenido textual sin interpretarlo como HTML.
    function texto(valor) {
        const elemento = document.createElement("span");
        elemento.textContent = valor;
        return elemento;
    }

    function actualizarSeleccion() {
        const pais = porCodigo.get(selector.value);

        seleccion.textContent = pais
            ? `${pais.nombre}: ${
                pais.visitado ? "ya visitado" : "sin marcar"
            }.`
            : "Selecciona un país en la lista o en el mapa.";
    }

    function contenidoPopup(pais) {
        const caja = document.createElement("div");

        const titulo = document.createElement("strong");
        titulo.textContent = pais.nombre;

        const detalle = document.createElement("p");
        detalle.textContent = pais.visitado
            ? "Visitado"
            : "Sin marcar";

        const boton = document.createElement("button");
        boton.type = "button";
        boton.className = "btn primary sm";

        boton.textContent = pais.visitado
            ? "Quitar visita"
            : "Marcar visitado";

        boton.addEventListener("click", () => {
            selector.value = pais.codigo;
            actualizarSeleccion();

            // Envía el formulario MVC con su token antifalsificación.
            formulario.requestSubmit(
                pais.visitado ? quitar : marcar
            );
        });

        caja.append(titulo, detalle, boton);

        return caja;
    }

    function enfocar(codigo) {
        const pais = porCodigo.get(codigo);

        if (!pais) return;

        selector.value = codigo;
        actualizarSeleccion();

        if (!mapa) return;

        if (indicador) {
            mapa.removeLayer(indicador);
        }

        mapa.setView(
            [pais.latitud, pais.longitud],
            4
        );

        // Permite localizar también los países muy pequeños.
        indicador = L.circleMarker(
            [pais.latitud, pais.longitud],
            {
                radius: 10,
                color: "#c45420",
                weight: 3,
                fillColor: "#ffbc70",
                fillOpacity: 0.6
            }
        )
            .addTo(mapa)
            .bindPopup(contenidoPopup(pais));

        indicador.openPopup();
    }

    selector.addEventListener(
        "change",
        () => enfocar(selector.value)
    );

    document.querySelectorAll("[data-mm-pais]")
        .forEach(boton => {
            boton.addEventListener("click", () => {
                enfocar(boton.dataset.mmPais);
            });
        });

    actualizarSeleccion();

    if (typeof L === "undefined" ||
        typeof topojson === "undefined") {
        estado.textContent =
            "No cargaron las bibliotecas del mapa. " +
            "Puedes usar el selector de países.";

        return;
    }

    async function iniciar() {
        try {
            const respuesta = await fetch(
                contenedor.dataset.mapaUrl,
                {
                    credentials: "same-origin"
                }
            );

            if (!respuesta.ok) {
                throw new Error("Mapa no disponible");
            }

            const atlas = await respuesta.json();

            if (!atlas.objects?.countries) {
                throw new Error("Atlas inválido");
            }

            mapa = L.map(contenedor, {
                minZoom: 0,
                maxZoom: 8,
                zoomSnap: 0.25,
                maxBounds: [
                    [-85, -210],
                    [85, 210]
                ],
                maxBoundsViscosity: 1
            });

            mapa.fitBounds(
                [
                    [-55, -180],
                    [80, 180]
                ],
                {
                    padding: [10, 10]
                }
            );

            mapa.attributionControl.addAttribution(
                'Geografía: ' +
                '<a href="https://www.naturalearthdata.com/">' +
                'Natural Earth</a> / ' +
                '<a href="https://github.com/topojson/world-atlas">' +
                'world-atlas</a>'
            );

            // Convierte el archivo compacto a geometrías para Leaflet.
            const geometria = topojson.feature(
                atlas,
                atlas.objects.countries
            );

            L.geoJSON(geometria, {
                // La Antártida no forma parte del catálogo de visitas.
                filter: feature => Number(feature.id) !== 10,

                style: feature => {
                    const pais = porNumero.get(
                        Number(feature.id)
                    );

                    return {
                        color: "#526775",
                        weight: 0.7,

                        fillColor: pais?.visitado
                            ? "#168568"
                            : "#d8e0e7",

                        fillOpacity: pais?.visitado
                            ? 0.9
                            : 0.65
                    };
                },

                onEachFeature: (feature, capa) => {
                    const pais = porNumero.get(
                        Number(feature.id)
                    );

                    if (!pais) return;

                    capa.bindTooltip(texto(pais.nombre));

                    capa.bindPopup(
                        () => contenidoPopup(pais)
                    );

                    capa.on("click", () => {
                        selector.value = pais.codigo;
                        actualizarSeleccion();
                    });
                }
            }).addTo(mapa);

            // Un pin por país visitado.
            datos.paises
                .filter(p => p.visitado)
                .forEach(pais => {
                    L.marker(
                        [pais.latitud, pais.longitud],
                        {
                            title: pais.nombre
                        }
                    )
                        .addTo(mapa)
                        .bindTooltip(texto(pais.nombre))
                        .bindPopup(
                            () => contenidoPopup(pais)
                        );
                });

            document.getElementById("mm-ver-mundo")
                .addEventListener("click", () => {
                    mapa.fitBounds(
                        [
                            [-55, -180],
                            [80, 180]
                        ],
                        {
                            padding: [10, 10]
                        }
                    );
                });

            estado.textContent =
                "Mapa listo. Pulsa un país o utiliza el selector " +
                "para registrar una visita.";
        } catch {
            estado.textContent =
                "No se pudo cargar el mapa. " +
                "Puedes seguir marcando países con el selector.";
        }
    }

    iniciar();
})();