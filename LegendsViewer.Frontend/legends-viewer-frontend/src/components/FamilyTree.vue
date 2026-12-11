<template>
    <div v-if="fullscreen == false" ref="cy" style="width: 100%; height: 360px;"></div>
    <div v-else ref="cy" style="width: 100%; height: 720px;"></div>
</template>

<script lang="ts">
import { defineComponent, onMounted, onBeforeUnmount, ref } from 'vue';
import cytoscape from 'cytoscape';
import dagre from 'cytoscape-dagre';

cytoscape.use(dagre);

export const leaderImageData = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAYAAADgdz34AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAYdEVYdFNvZnR3YXJlAHBhaW50Lm5ldCA0LjAuOWwzfk4AAAHsSURBVEhLYxgFgwIIQWlaAGEQ4QnEMSAGEcASiokB8UDsBWIYAPFXIDYEcfAAaXEhhufiwgxPgGxJiBBOYALE34FYB8QRkZdk+CfEx/AQyBYFCWABHOxsDMf3z2L4v3cGw39WZoajQDE2iBQGEBURYHgoJ8HwF8jmBgmwq8oxfN42ieE/ExPDXiCfBSSIBmZOLGH4//8sBPcVMfwHiUGkUAAr0IwDW4FmyYozvAXymcCiQNc/+HOa4X9rNlhjH1gQAdJivRn+/zuDsADEjvYEq02DKAEDRiCe2JbD8P/7MYb/3JwMNyDCQMDIyLD/0yGG/3+BlgQ5MfwDCsEi3dpIg+HXN6AGmOEwDBIz1mT4AVQDi/S4UBeGfyDLX+5m+A+0bQ9UHAzmX1wB0QiySFsJHEE+EsBIfbQV03AYvr+Z4b+oAMNToFovXRWG71+PQsTPLQX7bj7IYBho3tiP0HhrPcN/YIr5v28mQgwX3jMdaIkgRA9MDGQWyEyI0RCQPrUCVePrvah8fPjVHlQ+yCyQmRCjIcCrMhFVESUYZBbQTFAGhgO9GC/sisnBILOAZqpDjIYAMQdjhr/YFJODHU0YfgHN5IcYDQEsUqIMP9f3MvynBpYWY/gANJMZYjQCFANxA5VwARCPgpEBGBgAxBHRUN6IEB4AAAAASUVORK5CYII=)';
export const necromancerImageData = 'data:image/png;base64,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';
export const vampireImageData = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAYAAADgdz34AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAYdEVYdFNvZnR3YXJlAHBhaW50Lm5ldCA0LjAuOWwzfk4AAAQWSURBVEhLnVVbSFxXFL0zGRFCoBmF1o8GKzqjZZwa1H5USj5CAhZhKlJbFY0j1hgVn63ph7F1qthqmCYfEmnRWEURraC0ovGBoh92JJEqFN+jlakYH5D6qEa0ru597h0xSX1MFyzOPvt5zz773iudgHNElSyeCo2yuoQk4oeyeCKMxGJZdAGekvSIlgh5dyLefl2SphT5zDj/sVr9nNZweXsi9AmSBFr95O2r+ISYTfyGWEN8pFarx35QqaDVaid8fHxser3eZjAYbEajUTAwMNAWEBBg8/X1tXl5eY0+pAIatXqSY4k/Er8lck7OLf1dXFyMqakprKysYHd3F9Y7d/CrVovOzk6cBo5rvXAB1hs3ROzy8jImJiaQlZX1D+fmArPV1dWKu4yvoqLwOCIC7e3tiuZ4jI+Po+3KFXwZFqZoZJSXl3Pb7Fygu6ysTFEDe3t7uHXtGn6/dw+1tbU4ODgQZNjtdkGGU9/U1ISfb99GSWQkFhcXhY1RUFDABbq5wP3c3FxFDYyOjqKAAuxjY7BarcjPz9/nQpubmwgKChohPmG5rq4OOTk5e42Njehpa8PDBw/Q2tqqZAFSUlK4wH0uYI6OjlbUQFVVFerr67G6ugq6YHaK8fT0/D42NpblQGZcXBxYR/K7fn5+W8PDw+jt7UVJSYmSBQgPD2d/M1EyhIaGKmrAYrGgo6NDtIqmaZDsIUR+q78jvqaQZdYxumZmZkRMUVGRkgWgyXM+kKSmcXym6FFYWIiWlhYh+/v7V7DDEagVHkXe1tYW+vr6kJmZKeJ4mjQazTOyHfr+srS0JC4tOTkZXV1dwtFkMnWQzZ34DvE88X1iEPENIiNMp9NVsC/fXWJiomgty2Rrl11k5PX09GBhYQFmsxmDg4OiAF3in/QkX5A9mY5cSy3LJDnC29t7gFYP2g/FxMQI5+npaWRkZKC/vx81NTVc4DPiIYw8t/zkaWlpGBgYEAUaGhoQHBz8Gw3BYnNzM6Kioh7TvsVms4Hu7Y/4+Pi/SktLn7Pv5OQkTxwqKytFDsrJpz6EKjEhwVFBs5+dnX04btxbnoa1tTXs7++LoztfPn7rk5KSMD8/L/ZDQ0NIT08XQxISEuLgnHJqBQadrvLrmzcxOzsrEjnhcDgU6VUctfEbzcxKTcU5lapSSfsCrsddvaq4/398IM//dTnli9Bc9vB4aqE+8iXxpfNJuAXcjvX1dWxvb2NnZ0esGxsbQj83N4eRkRHROuvdu/C9dOkp55JTvoRkd3drt5sbP8GnxPeIJmI8MZXIn1+ejHzi58Qc4i0i2/nHlDdw8SLedHOzknws9GTlz+xZfpUvw2SRY/Xy9hjoJOknWqLlnUv4yCDHnoq3iJGy6BL41Bx7Jjg/ZK7gP2Ik6V89SVqJoK3vSAAAAABJRU5ErkJggg==';
export const werebeastImageData = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAYAAADgdz34AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAYdEVYdFNvZnR3YXJlAHBhaW50Lm5ldCA0LjAuOWwzfk4AAALhSURBVEhLrVbNSmpRFPZJus9gZmGS4L9NIhQKSQdOhDBBEpUyCpLURkWpNFDIUMOgTBv1QD1Bw6J197c4+7D3Oda9cO+Cz3PO2mt962f/6fhJXC7XgkB5cXHxVTzfxPMDMN6hK8PGMP97cTqdvwTBUOBzbW2NMpkMHR4eUr1eZ+AdOozBBrbwMdx/FmG8I7J6j0Qi1Gg0aDqd0svLCz9rtRr1ej3+ljrYwBY+8DVo5otR8tfe3h49Pz/TcDhk0oeHByYSY+R2u+ns7MwMAsAWPvAFh0Gni5H519HRkemYTCaZdGtri6rVKr8Dy8vLdHt7qwUB4AsOWyXonxh4RxaqQzweZ8KlpSU6ODgwAwCoSLWVMCp51+YEk4Q+olQYNZtNarfb1Ol0yOPxcMatVosDgTyVSpm2VkAPLnAyuXBYEB+fMqPJZMJE6PXl5SWNRiO6ubmh2WzG391u10ZqBbjACW6eWCw3uVqAUCjEmW5ubrJ+f3+fvF4v6xAc+p8CwQec4EZ7XrGm5SAm7+TkhLa3t+n8/JxyuRwTWxGLxTRSK8AJblTwho0DJSKvrKxwz6+vrzmY7LsVgUDARqoCnMLuDRV8YHfKAWQOgkQiQaVSSSNVcXx8rBFaAU5w2wI8Pj5SoVCgcrlM6XTaRozqKpWKRjYPZgDhZLbICmwwlbhYLNLd3R2PjcdjbsPp6Sk9PT3ZfNUWaZOsQq0ArZN6udblWDQapcFgoPmqk2xbphJolSQJBoOmDTKWy1YCq036actU/GgbTcXV1ZVGsru7yxsOY/1+XwuSz+dNP22jQcSHdlRIgAzlSxJgfX2dW+fz+TT9xcUF+9iOCsh3hx2AKnBsqGRWbGxsmJXNPewgIqLtuJbA4be6umojBvx+v7myvj2upYhB7cJRg+DQQ5/D4TDvbkxiNpul+/t7tjUy//7CkWJUYrsy5wFjsDGW7J+vTCnoHyZJ4P9f+qqIrP7xb4vD8RsUqEDd6L8qtAAAAABJRU5ErkJggg==';
export const ghostImageData = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAYAAADgdz34AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAYdEVYdFNvZnR3YXJlAHBhaW50Lm5ldCA0LjAuOWwzfk4AAAQtSURBVEhLnVZJbFtFGDa0tGUTEpCc4MoBiVy4RFwicai4NT3kgnqoglUoKgdEGgQCGagavL7YbhtVCOgiurhBsRtFarO0JS2tiVclQWlcN4uTponXeHfsPHuYb96MHbeAC7/06b03nv/7/u3Ns6qRaTSa7aZe/YejYyPjd5y3UxTZ8Vs3PGar1E1/e45v+39mNBpfdVwecCWTyUqpVCIbGxsUBVIsFkk+nyNXh6/co3ve4Nv/m3V0dGy7POS4tbm5SUqlIkWJX4tUQBHC/bXrYwGdTvcid3tyM5kNH6TTKRY5RGRZZhCCQgRZnTrzYw93e3K7efOGV5BRIUpcIuVymQnQkpFCIc/IC4UCcU7cTqFX3LWxabXal3x+Nw2+SOz2AdLc3EwMBgMTcDjspKmpieh0Wi6QJw8frshak7aVuze2o4ajby6GFkoow+HDXaSl5S3Svredlaj63L6HlQgC2WyGmK2mfdy9sWmNR94Jh9cqIHA675BDn3zMIkc/nE4ne0ZmIMc0oUxU4BB3b2ySpN+TSqHOykjKMnpRmyL0AdmBPJfLslIZJX03d29sdHMXCMWUQKQGZXpE9BDA2vE+q5a7NzbHoP00pgaOIBWRC5GtAqg/rsMjV0a4+78bJsjjdSUVUuUdgJgokcggn8+z6DOZNBtjl3si19PT8wqn+Wez9V/oByHqjqnBaOJevBNiNEGezaYJepVMJpjQuQtnh+j78DSnetzMx6SPYrFoWRBXKpWqADJA9GIsQZ5OK+SJRIysr8fJ6upK2XrC/PfNpqV5ze/3phEpCMvl2tGwtbGIfG1ttUoOYggAePb6PEW9Wd/CaWt29pfTJ0SUW5uqRKs0UkQeDN6rRv4oMpkUuWg7N8RpFdNc0uzAWY8Ia8ixqMPhVVZfpZlJWvN1MjnpJ7FYpI4Y+8S9z+8tGY1HXuf09OSk58jSckgW0QIgzOVyZG4uWG0kyoGrz+chDx4s1QlEo+HqWiQSJpLFeIDTo7mm92lzGREiBDB6iUSczMz8WVdnwONxUeH7dWtAIHCXxONRlqnO8P03nF6lOvlDnwTySGStSoYslpdDZHp6qo4kHo8Rt9tFZmdn6tYBCCALBEjH/SojN1lMbbOBu5tQhbMQQFPhMDU1WUeCTF2uCZbZ1nVgfv4+WViYYxyhpUXZYpHUKmOvrt0xOBCUzHqL2drbT6MuYwMygIDL/YcsosJ6NBohdJzpJAXI5JRfnpsPVkR/0HiLVRrTfPu11nbp/O8mk+4rlgW1pyi2t7a2vtz/q22afs2K9Hsc+vyLzwy739vd2ane/93xvmO/jY4NFygqF23nF7u6P/2p7d02tfpA55enzvw8fu36aGJwyL5y8KD6bcq1i2Ib533MsIjXHRvwGdxBAQf8RXme4gV+fZZiJ8UzFNiH/Y8cEyrVX3mEHgOFKQYMAAAAAElFTkSuQmCC';


export default defineComponent({
    name: 'FamilyTree',
    props: {
        data: {
            type: Object,
            required: true,
        },
        fullscreen: {
            type: Boolean,
            default: false
        }
    },
    setup(props) {
        const cy = ref<HTMLDivElement | null>(null);

        let graph: cytoscape.Core | undefined;
        onBeforeUnmount(() => graph?.destroy());

        onMounted(() => {
            if (cy.value) {
                const cyInstance = cytoscape({
                    container: cy.value,
                    zoom: .5,
                    wheelSensitivity: 0.1,
                    elements: {
                        nodes: props.data.nodes,
                        edges: props.data.edges
                    }, // Family tree data will be passed as prop
                    style: [
                        {
                            selector: 'node',
                            style: {
                                'shape': 'roundrectangle',
                                'width': 'label',
                                'height': 'label',
                                'content': 'data(label)',
                                'text-wrap': 'wrap',
                                'font-family': 'Helvetica',
                                'font-size': 12,
                                'text-valign': 'center',
                                'color': '#eee',
                                "padding-top": '6px'
                            },
                        },
                        {
                            selector: 'node.current',
                            style: {
                                'background-blacken': 0.1,
                                'border-width': '2px',
                                'border-style': 'dashed',
                                'border-color': 'orange'
                            },
                        },
                        {
                            selector: 'node.dead',
                            style: {
                                'background-opacity': 0.3,
                                'border-opacity': 0.3,
                            },
                        },
                        {
                            selector: 'node.male',
                            style: {
                                'background-color': 'blue',
                            },
                        },
                        {
                            selector: 'node.female',
                            style: {
                                'background-color': 'magenta',
                            },
                        },
                        {
                            selector: 'node.leader',
                            style: {
                                'shape': 'round-octagon',
                                'background-image': 'url(' + leaderImageData + ')',
                                'background-width': '24px',
                                'background-height': '24px',
                                'background-position-y': '2px',
                                'padding-left': '30px',
                            },
                        },
                        {
                            selector: 'node.necromancer',
                            style: {
                                'shape': 'round-hexagon',
                                'background-blacken': 0.1,
                                'background-image': 'url(' + necromancerImageData + ')',
                                'background-width': '24px',
                                'background-height': '24px',
                                'background-position-y': '2px',
                                'padding-left': '36px',
                            },
                        },
                        {
                            selector: 'node.vampire',
                            style: {
                                'shape': 'hexagon',
                                'background-blacken': 0.2,
                                'background-image': 'url(' + vampireImageData + ')',
                                'background-width': '24px',
                                'background-height': '24px',
                                'background-position-y': '2px',
                                'padding-left': '36px',
                            },
                        },
                        {
                            selector: 'node.werebeast',
                            style: {
                                'shape': 'hexagon',
                                'background-blacken': 0.1,
                                'background-image': 'url(' + werebeastImageData + ')',
                                'background-width': '24px',
                                'background-height': '24px',
                                'background-position-y': '2px',
                                'padding-left': '36px',
                            },
                        },
                        {
                            selector: 'node.ghost',
                            style: {
                                'shape': 'hexagon',
                                'background-blacken': -0.1,
                                'background-image': 'url(' + ghostImageData + ')',
                                'background-width': '24px',
                                'background-height': '24px',
                                'background-position-y': '2px',
                                'padding-left': '36px',
                            },
                        },
                        { selector: 'node.livingMember', style: { 'background-color': '#276451', 'padding-left': '8px', 'padding-right': '8px' } },
                        { selector: 'node.deceasedMember', style: { 'background-color': '#505669', 'padding-left': '8px', 'padding-right': '8px' } },
                        { selector: 'node.distinguished', style: { 'border-width': 3, 'border-color': '#dbab55' } },
                        {
                            selector: 'edge',
                            style: {
                                'width': '2px',
                                'line-color': '#666',
                                'curve-style': 'straight'
                            },
                        },
                        { selector: 'edge.descent', style: { 'curve-style': 'bezier', 'target-arrow-shape': 'triangle', 'target-arrow-color': '#888' } },
                        { selector: 'edge.marriage', style: { 'line-style': 'dashed', 'line-color': '#bc9078' } },
                    ],
                    layout: {
                        name: 'dagre',
                    },
                });

                graph = cyInstance;
                cyInstance.center();

                cyInstance.on('tap', 'node', (evt) => {
                    const node = evt.target;
                    const href = node.data('href');

                    if (href) {
                        window.location.href = href;  // Navigates to the URL in the same tab
                    }
                });
 
                // Add cursor change on hover
                cyInstance.on('mouseover', 'node', () => {
                    cyInstance.container()!.style.cursor = 'pointer';
                });

                cyInstance.on('mouseout', 'node', () => {
                    cyInstance.container()!.style.cursor = '';
                });
           }
        });

        return {
            cy,
        };
    },
});
</script>

<style scoped>
/* Additional styles can be added here */
</style>