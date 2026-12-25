// Gearhead Mech Pro Web - the ribbon: one tab per menu of the desktop application, its sub menus as groups of large
// buttons. Each button runs the command of its menu item through the Python API (or the Edit commands of the
// session); a dialog of the desktop application is the API dialog of the same call here.

import { el, clear, showMenu, toast, py } from './util.js';
import { errorText } from './api.js';
import { openApiDialog } from './apiform.js';

export function buildRibbon(ctx) {
  const api = (path, options = {}) => () => openApiDialog(ctx, { path, ...options });
  const only = (...names) => name => names.includes(name);
  const starts = prefix => name => name.startsWith(prefix);
  const step = (member, title) => () => ctx.withStep(stepName => openApiDialog(ctx, {
    path: 'pmx.model.steps[' + py.str(stepName) + '].' + member, title: title + ' - ' + stepName, filter: starts('add')
  }));
  const python = (code, label, after) => async () => {
    const result = await ctx.session?.python(code);
    if (!result) return;
    ctx.panels.echo(code, result);
    if (result.failed) toast(errorText(result.error), 'error');
    else { if (label) toast(label); ctx.afterModelChange(); after?.(); }
  };
  const view = (orientation) => () => ctx.viewport.request({ orientation });
  const B = (label, icon, action, title) => ({ label, icon, action, title });

  return [
    { name: 'Edit', groups: [
      { caption: 'History', buttons: [
        B('Undo', '\u21B6', () => ctx.undo(), 'Edit - Undo'),
        B('Redo', '\u21B7', () => ctx.redo(), 'Edit - Redo'),
        B('Edit History', '\u2630', () => ctx.panels.showTab('history')),
        B('Regenerate', '\u27F3', () => ctx.regenerate(), 'Edit - Regenerate History')
      ] },
      { caption: 'Model', buttons: [
        B('New Model', '\u2795', () => ctx.newModel()),
        B('Properties', 'P', api('pmx.model.properties', { title: 'Model properties' })),
        B('Parameters', '\u03C0', api('pmx.model.parameters', { title: 'Parameters' })),
        B('Keywords', 'K', api('pmx.model.keywords', { title: 'CalculiX keywords' }))
      ] },
      { caption: 'Tree', buttons: [
        B('Groups', '\u{1F5C0}', api('pmx.model.tree', { title: 'Model tree groups' })),
        B('Refresh', '\u21BB', () => ctx.refreshTree())
      ] }
    ] },
    { name: 'View', groups: [
      { caption: 'Orientation', buttons: [
        B('Front', 'F', view('Front')), B('Back', 'Bk', view('Back')), B('Top', 'T', view('Top')),
        B('Bottom', 'Bo', view('Bottom')), B('Left', 'L', view('Left')), B('Right', 'R', view('Right')),
        B('Isometric', 'Iso', view('Isometric')), B('Normal', 'N', view('Normal'))
      ] },
      { caption: 'Camera', buttons: [
        B('Zoom to Fit', '\u2922', () => ctx.viewport.request({ zoom_to_fit: true })),
        B('Capture', '\u2399', () => ctx.viewport.capture()),
        B('Camera...', '\u25CE', api('pmx.view', { title: 'Camera', filter: only('rotate', 'look_at', 'set_parameters', 'get_parameters', 'set_orientation') }))
      ] },
      { caption: 'Display', buttons: [
        B('Exploded', '\u2725', api('pmx.view', { method: 'apply_exploded_view', filter: only('apply_exploded_view', 'remove_exploded_view'), title: 'Exploded view' })),
        B('Annotations', 'A', api('pmx.view.annotations', { title: 'Annotations' })),
        B('Display', '\u25D1', () => ctx.display(document.querySelector('#ribbon .rbtn[title="Display"]'))),
        B('Section', '\u2702', () => ctx.section()),
        B('Show All', '\u25C9', () => ctx.showAllParts()),
        B('Select', '\u2316', () => ctx.viewport.startPick({ target: null, onDone: null }))
      ] }
    ] },
    { name: 'Geometry', groups: [
      { caption: 'File', buttons: [
        B('Import', '\u21E9', () => ctx.files.importDialog()),
        B('Export', '\u21E7', api('pmx', { method: 'export_geometry', filter: only('export_geometry'), title: 'Export geometry' }))
      ] },
      { caption: 'Part', buttons: [
        B('Transform', '\u2B0C', api('pmx.model.geometry.parts', { method: 'translate', filter: only('translate', 'rotate', 'mirror', 'scale'), title: 'Transform' })),
        B('Compound', '\u2687', api('pmx.model.geometry.parts', { method: 'add_compound', filter: n => /compound|swap|extract|sub_part|group_split|fuse_bodies/.test(n), title: 'Compound and sub-parts' })),
        B('Properties', 'P', api('pmx.model.geometry.parts', { method: 'replace_properties', filter: n => /replace_properties|color|opacity|element_type|hide|show/.test(n), title: 'Part properties' })),
        B('All', '\u2630', api('pmx.model.geometry.parts', { title: 'Geometry parts' }))
      ] },
      { caption: 'Repair', buttons: [
        B('Repair', '\u{1F527}', api('pmx.model.geometry.parts', { method: 'repair', filter: only('repair', 'repair_preview'), title: 'Repair' })),
        B('Defeature', '\u2702', api('pmx.model.geometry.parts', { method: 'defeature', filter: only('defeature', 'delete_cad_faces', 'fuse_faces', 'offset_face'), title: 'Defeature' })),
        B('Split', '\u2A09', api('pmx.model.geometry.parts', { method: 'split_solid', filter: only('split_solid', 'split_face', 'split_periodic_faces'), title: 'Split' })),
        B('Shell / Solid', '\u25A3', api('pmx.model.geometry.parts', { method: 'convert_shell_to_solid', filter: n => /convert|flip_face/.test(n), title: 'Shell and solid' }))
      ] },
      { caption: 'STL', buttons: [
        B('Edges by Angle', '\u2220', api('pmx.model.geometry.parts', { method: 'find_edges_by_angle', filter: only('find_edges_by_angle'), title: 'Find model edges' })),
        B('STL Tools', '\u25B3', api('pmx.model.geometry.parts', { method: 'flip_stl_normals', filter: n => /stl/.test(n), title: 'STL tools' }))
      ] }
    ] },
    { name: 'Mesh', groups: [
      { caption: 'Setup', buttons: [
        B('Mesh Setup', '\u2317', api('pmx.model.mesh.setup_items', { filter: starts('add'), title: 'Mesh setup items' })),
        B('Edit Setup', '\u270E', api('pmx.model.mesh.setup_items', { title: 'Mesh setup items' }))
      ] },
      { caption: 'Mesh', buttons: [
        B('Create Mesh', '\u25A6', () => ctx.meshParts()),
        B('Element Order', '2\u00B0', api('pmx.model.mesh', { method: 'change_element_order', filter: only('change_element_order'), title: 'Element order' })),
        B('Remesh', '\u21BA', api('pmx.model.mesh', { method: 'remesh_elements', filter: only('remesh_elements'), title: 'Remesh' }))
      ] },
      { caption: 'Tools', buttons: [
        B('Boundary Layer', '\u2261', api('pmx.model.mesh', { method: 'generate_boundary_layer', filter: only('generate_boundary_layer'), title: 'Boundary layer' })),
        B('Thicken Shell', '\u25A4', api('pmx.model.mesh', { method: 'thicken_shell_mesh', filter: only('thicken_shell_mesh'), title: 'Thicken shell mesh' })),
        B('Split Mesh', '\u2AF6', api('pmx.model.mesh', { method: 'split_part_mesh_using_surface', filter: only('split_part_mesh_using_surface'), title: 'Split mesh' })),
        B('Update Nodes', '\u21C4', () => ctx.files.pick({ title: 'Update nodal coordinates from file', onPick: path => ctx.files.runCommand('update_nodal_coordinates', path) }))
      ] },
      { caption: 'Mesh Entities', buttons: [
        B('Nodes', '\u2022', api('pmx.model.nodes', { title: 'Nodes' })),
        B('Elements', '\u25B2', api('pmx.model.elements', { title: 'Elements' })),
        B('Mesh Parts', '\u2630', api('pmx.model.parts', { title: 'Mesh parts' }))
      ] }
    ] },
    { name: 'Model', groups: [
      { caption: 'Regions', buttons: [
        B('Node Set', 'N', api('pmx.model.node_sets', { title: 'Node sets' })),
        B('Element Set', 'E', api('pmx.model.element_sets', { title: 'Element sets' })),
        B('Surface', 'S', api('pmx.model.surfaces', { title: 'Surfaces' })),
        B('Ref. Point', 'RP', api('pmx.model.reference_points', { title: 'Reference points' })),
        B('Coord. System', 'CS', api('pmx.model.coordinate_systems', { title: 'Coordinate systems' }))
      ] },
      { caption: 'Model', buttons: [
        B('Parameters', '\u03C0', api('pmx.model.parameters', { title: 'Parameters' })),
        B('Properties', 'P', api('pmx.model.properties', { title: 'Model properties' })),
        B('Keywords', 'K', api('pmx.model.keywords', { title: 'CalculiX keywords' }))
      ] }
    ] },
    { name: 'Property', groups: [
      { caption: 'Material', buttons: [
        B('Material', 'M', api('pmx.model.materials', { title: 'Materials' })),
        B('Library', '\u{1F4DA}', () => ctx.files.pick({ title: 'Import materials from an .inp file', extensions: ['.inp'], onPick: path => ctx.files.runCommand('import_materials', path) }))
      ] },
      { caption: 'Section', buttons: [
        B('Section', '\u25A5', api('pmx.model.sections', { title: 'Sections' })),
        B('Orientation', '\u27F2', api('pmx.model.material_orientations', { title: 'Material orientations' }))
      ] }
    ] },
    { name: 'Interaction', groups: [
      { caption: 'Constraint', buttons: [B('Constraint', '\u29C9', api('pmx.model.constraints', { title: 'Constraints' }))] },
      { caption: 'Contact', buttons: [
        B('Interaction', '\u2194', api('pmx.model.surface_interactions', { title: 'Surface interactions' })),
        B('Contact Pair', '\u21C6', api('pmx.model.contact_pairs', { title: 'Contact pairs' }))
      ] }
    ] },
    { name: 'Distribution', groups: [{ caption: 'Distribution', buttons: [B('Distribution', '\u223F', api('pmx.model.distributions', { title: 'Distributions' }))] }] },
    { name: 'Amplitude', groups: [{ caption: 'Amplitude', buttons: [B('Amplitude', '\u223C', api('pmx.model.amplitudes', { title: 'Amplitudes' }))] }] },
    { name: 'Initial Condition', groups: [{ caption: 'Initial Condition', buttons: [B('Initial Cond.', 'IC', api('pmx.model.initial_conditions', { title: 'Initial conditions' }))] }] },
    { name: 'Step', groups: [
      { caption: 'Step', buttons: [B('Step', '\u25B6', api('pmx.model.steps', { title: 'Steps' }))] },
      { caption: 'Output', buttons: [
        B('History Output', 'HO', step('history_outputs', 'History outputs')),
        B('Field Output', 'FO', step('field_outputs', 'Field outputs'))
      ] },
      { caption: 'Loading', buttons: [
        B('Boundary Cond.', '\u22A5', step('bcs', 'Boundary conditions')),
        B('Load', '\u2193', step('loads', 'Loads')),
        B('Defined Field', 'DF', step('defined_fields', 'Defined fields'))
      ] }
    ] },
    { name: 'Analysis', groups: [
      { caption: 'Analysis', buttons: [
        B('New', '\u2795', api('pmx.jobs', { method: 'add', filter: starts('add'), title: 'Analyses' })),
        B('Run', '\u25B6', () => ctx.withJob(name => ctx.jobs.run(name))),
        B('Check', '\u2714', () => ctx.withJob(name => ctx.jobs.check(name))),
        B('Kill', '\u25A0', () => ctx.withJob(name => ctx.jobs.kill(name))),
        B('Monitor', '\u{1F4C8}', () => ctx.panels.showTab('jobs'))
      ] },
      { caption: 'Results', buttons: [B('Open Results', '\u{1F4CA}', () => ctx.withJob(name => ctx.jobs.openResults(name)))] },
      { caption: 'Input File', buttons: [
        B('CalculiX .inp', '.inp', () => ctx.files.saveAs('export_calculix', '.inp')),
        B('Abaqus .inp', 'ABQ', () => ctx.files.saveAs('export_abaqus', '.inp'))
      ] }
    ] },
    { name: 'Results', groups: [
      { caption: 'Results', buttons: [
        B('Open', '\u{1F4C2}', () => ctx.files.pick({ title: 'Open a results file', extensions: ['.frd', '.foam', '.odb', '.dat'], onPick: path => ctx.files.runCommand('open_results', path) })),
        B('Results', '\u2630', api('pmx.results', { title: 'Results' })),
        B('Show', '\u{1F441}', () => ctx.setView('results'))
      ] },
      { caption: 'Plot', buttons: [
        B('Plot', '\u25D0', api('pmx.view', { method: 'set_result_field', filter: n => /result|legend|deformation/.test(n), title: 'Result plot' })),
        B('Legend Range', '\u2195', api('pmx.view', { method: 'set_legend_range', filter: only('set_legend_range', 'reset_legend_range'), title: 'Legend range' })),
        B('Min / Max', '\u2195', api('pmx.view.annotations', { method: 'show_min_max', filter: only('show_min_max', 'get_min_max'), title: 'Min and max labels' })),
        B('Animate', '\u25B6', () => ctx.animate()),
        B('XY Plot', '\u2197', () => ctx.chooseHistoryPlot())
      ] },
      { caption: 'Outputs', buttons: [
        B('Field Output', 'FO', api('pmx.results.current.field_outputs', { title: 'Result field outputs' })),
        B('History Output', 'HO', api('pmx.results.current.history_outputs', { title: 'Result history outputs' }))
      ] },
      { caption: 'Export', buttons: [
        B('Export', '\u21E7', api('pmx', { method: 'export_results', filter: only('export_results'), title: 'Export results' })),
        B('Capture', '\u2399', () => ctx.viewport.capture())
      ] }
    ] },
    { name: 'Tools', groups: [
      { caption: 'Settings', buttons: [B('Settings', '\u2699', () => ctx.settingsDialog())] },
      { caption: 'Python', buttons: [
        B('Console', '>_', () => ctx.panels.showTab('console')),
        B('Script Editor', '\u270E', () => ctx.panels.showTab('editor')),
        B('API Explorer', '{ }', () => ctx.apiExplorer())
      ] },
      { caption: 'Automation', buttons: [
        B('Automation Server', '\u{1F916}', () => ctx.automationDialog()),
        B('Session Log', '\u2263', () => ctx.sessionLog())
      ] },
      { caption: 'Workspace', buttons: [{ ...B('Files', '\u{1F4C1}', () => ctx.panels.showTab('files')), always: true }] }
    ] },
    { name: 'Help', groups: [
      { caption: 'Help', buttons: [
        { ...B('Guide', '?', () => ctx.guideDialog()), always: true },
        B('Python API', 'pmx', () => ctx.apiExplorer()),
        { ...B('About', 'i', () => ctx.aboutDialog()), always: true }
      ] }
    ] }
  ];
}

function selectTab(ctx, tabs, name) {
  ctx.ribbonTab = name;
  localStorage.setItem('gearhead.ribbon', name);
  renderRibbon(ctx, tabs, name);
}

// A ribbon too narrow for all tabs lists the last ones, but never the selected one, in the drop down of a chevron
export function layoutTabs(ctx, tabs, activeName) {
  const nav = document.getElementById('tabs');
  const more = document.getElementById('moreTabs');
  const buttons = [...document.getElementById('ribbonTabs').children];
  for (const button of buttons) button.classList.remove('hidden');
  more.classList.add('hidden');
  const fits = () => nav.scrollWidth <= nav.clientWidth;
  if (fits()) return;
  more.classList.remove('hidden');
  const hidden = [];
  for (const button of [...buttons].reverse()) {
    if (fits()) break;
    if (button.textContent === activeName) continue;
    button.classList.add('hidden');
    hidden.unshift(button.textContent);
  }
  more.onclick = () => showMenu(more, hidden.map(name => ({ label: name, action: () => selectTab(ctx, tabs, name) })));
}

// Without a session only the commands marked 'always' work
export function renderRibbon(ctx, tabs, activeName) {
  const tabBar = clear(document.getElementById('ribbonTabs'));
  const ribbon = clear(document.getElementById('ribbon'));
  for (const tab of tabs) {
    tabBar.append(el('button', { class: tab.name === activeName ? 'active' : '', text: tab.name,
                                 onclick: () => selectTab(ctx, tabs, tab.name) }));
  }
  layoutTabs(ctx, tabs, activeName);
  const tab = tabs.find(t => t.name === activeName) || tabs[0];
  for (const group of tab.groups) {
    const buttons = el('div', { class: 'rbuttons' });
    for (const button of group.buttons) {
      const node = el('button', { class: 'rbtn', title: button.title || button.label, disabled: !ctx.session && !button.always },
                      el('span', { class: 'ico', text: button.icon }), el('span', { text: button.label }));
      node.addEventListener('click', () => {
        try { button.action(); } catch (error) { toast(error.message, 'error'); }
      });
      buttons.append(node);
    }
    const caption = el('div', { class: 'rcaption', text: group.caption + ' \u2304', style: { cursor: 'pointer' } });
    caption.addEventListener('click', () => showMenu(caption, group.buttons.map(b => ({ label: b.label, action: b.action, disabled: !ctx.session && !b.always }))));
    ribbon.append(el('div', { class: 'rgroup' }, buttons, caption));
  }
}
