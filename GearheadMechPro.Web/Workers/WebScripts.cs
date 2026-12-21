// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

namespace GearheadMechPro.Web.Workers;

/// <summary>
/// The Python the web front runs to read a session: the model tree as the desktop shows it, and the values of
/// one item for the property panel. Both only read, so nothing is recorded in the command history, and both
/// print one line of JSON.
/// </summary>
public static class WebScripts
{
    /// <summary>The three trees (geometry, FE model, results) with groups, item paths and states.</summary>
    public const string Tree = """
import json as _gh_json
def _gh_tree():
    def safe(f, d=None):
        try:
            return f()
        except Exception:
            return d
    def names(expr):
        return [str(n) for n in safe(lambda: list(eval(expr).get_names()), [])]
    step_types = {'history_outputs': 'history_outputs', 'field_outputs': 'field_outputs',
                  'boundary_conditions': 'bcs', 'loads': 'loads', 'defined_fields': 'defined_fields'}
    labels = {'parts': 'Parts', 'mesh_setup_items': 'Mesh setup', 'node_sets': 'Node sets',
              'element_sets': 'Element sets', 'surfaces': 'Surfaces', 'reference_points': 'Reference points',
              'coordinate_systems': 'Coordinate systems', 'materials': 'Materials', 'sections': 'Sections',
              'material_orientations': 'Material orientations', 'constraints': 'Constraints',
              'surface_interactions': 'Surface interactions', 'contact_pairs': 'Contact pairs',
              'distributions': 'Distributions', 'amplitudes': 'Amplitudes', 'initial_conditions': 'Initial conditions',
              'jobs': 'Analyses', 'history_outputs': 'History outputs', 'field_outputs': 'Field outputs',
              'boundary_conditions': 'Boundary conditions', 'loads': 'Loads', 'defined_fields': 'Defined fields',
              'steps': 'Steps'}
    def collection_path(view, item_type, step=None):
        if view == 'geometry':
            return {'parts': 'pmx.model.geometry.parts', 'mesh_setup_items': 'pmx.model.mesh.setup_items'}.get(item_type)
        if view == 'results':
            return 'pmx.results.current.mesh.' + item_type
        if item_type in step_types:
            return 'pmx.model.steps[%r].%s' % (step, step_types[item_type])
        if item_type == 'jobs':
            return 'pmx.jobs'
        return 'pmx.model.' + item_type
    def item_info(collection, collection_expr, name):
        info = {'name': name, 'path': '%s[%r]' % (collection_expr, name)}
        item = safe(lambda: collection[name])
        if item is not None:
            for attribute in ('active', 'valid', 'visible', 'item_type', 'status'):
                value = safe(lambda: getattr(item, attribute))
                if isinstance(value, (bool, str)):
                    info[attribute] = value
        return info
    def entries(collection, collection_expr, layout):
        result = []
        for entry in layout:
            if isinstance(entry, dict):
                result.append({'group': str(entry.get('group_name')), 'groupId': str(entry.get('group_id')),
                               'children': entries(collection, collection_expr, list(entry.get('items') or []))})
            else:
                result.append(item_info(collection, collection_expr, str(entry)))
        return result
    def branch(view, item_type, step=None):
        expr = collection_path(view, item_type, step)
        if expr is None:
            return None
        collection = safe(lambda: eval(expr))
        if collection is None:
            return None
        if step is None:
            layout = safe(lambda: list(pmx.model.tree.get_layout(view, item_type)), None)
        else:
            layout = safe(lambda: list(pmx.model.tree.get_layout(view, item_type, step)), None)
        if layout is None:
            layout = names(expr)
        return {'type': item_type, 'label': labels.get(item_type, item_type), 'path': expr,
                'step': step, 'children': entries(collection, expr, layout)}
    model = pmx.model
    tree = {'model': {'open': bool(safe(lambda: model.is_open(), False)), 'name': str(safe(lambda: model.name, '')),
                      'modelSpace': str(safe(lambda: model.properties.model_space, '')),
                      'unitSystem': str(safe(lambda: model.properties.unit_system, ''))},
            'currentView': str(safe(lambda: pmx.view.current, 'geometry')), 'views': {}}
    for view in ('geometry', 'femodel', 'results'):
        types = [str(t) for t in safe(lambda: list(pmx.model.tree.get_item_types(view)), [])]
        branches = []
        for item_type in types:
            if item_type in step_types:
                continue
            node = branch(view, item_type)
            if node is not None:
                branches.append(node)
        if view == 'femodel':
            steps = []
            for step in names('pmx.model.steps'):
                info = item_info(pmx.model.steps, 'pmx.model.steps', step)
                info['children'] = [b for b in (branch(view, t, step) for t in step_types if t in types) if b is not None]
                steps.append(info)
            index = len(branches)
            for i, b in enumerate(branches):
                if b['type'] == 'jobs':
                    index = i
            branches.insert(index, {'type': 'steps', 'label': 'Steps', 'path': 'pmx.model.steps', 'step': None,
                                    'children': steps})
        tree['views'][view] = branches
    results = {'names': names('pmx.results'), 'current': str(safe(lambda: pmx.results.current.name, '') or ''),
               'fields': [], 'fieldOutputs': [], 'historyOutputs': [], 'steps': []}
    if results['current']:
        current = pmx.results.current
        results['unitSystem'] = str(safe(lambda: current.unit_system, ''))
        results['fileName'] = str(safe(lambda: current.file_name, ''))
        for step_id in safe(lambda: [int(i) for i in current.steps.get_ids()], []):
            increments = []
            for increment_id in safe(lambda: [int(i) for i in current.steps[step_id].increments.get_ids()], []):
                time = safe(lambda: float(current.steps[step_id].increments[increment_id].step_time), 0.0)
                increments.append({'id': increment_id, 'time': time})
            results['steps'].append({'id': step_id, 'increments': increments})
        shown = safe(lambda: dict(pmx.view.get_result_field() or {}), {}) or {}
        results['field'] = shown
        step_id = shown.get('step_id')
        increment_id = shown.get('increment_id')
        if step_id is None and results['steps']:
            step_id = results['steps'][-1]['id']
            increment_id = results['steps'][-1]['increments'][-1]['id'] if results['steps'][-1]['increments'] else None
        if step_id is not None and increment_id is not None:
            fields_expr = 'pmx.results.current.steps[%d].increments[%d].fields' % (int(step_id), int(increment_id))
            for field in names(fields_expr):
                components = names('%s[%r].components' % (fields_expr, field))
                results['fields'].append({'name': field, 'components': components})
        for output in names('pmx.results.current.field_outputs'):
            results['fieldOutputs'].append({'name': output, 'path': 'pmx.results.current.field_outputs[%r]' % output})
        for output in names('pmx.results.current.history_outputs'):
            results['historyOutputs'].append({'name': output, 'path': 'pmx.results.current.history_outputs[%r]' % output})
        view = {}
        for key in ('result_type', 'deformation_type', 'deformation_factor', 'undeformed_model'):
            view[key] = safe(lambda: getattr(pmx.view, key), None)
        results['view'] = view
    tree['results'] = results
    jobs = []
    for job in names('pmx.jobs'):
        j = safe(lambda: pmx.jobs[job])
        jobs.append({'name': job, 'status': str(safe(lambda: j.status, '')),
                     'isUpToDate': bool(safe(lambda: j.is_up_to_date, False))})
    tree['jobs'] = jobs
    return tree
print(_gh_json.dumps(_gh_tree(), default=str))
""";

    /// <summary>The values of the named members of one API object, and its own named values (get_value_names).</summary>
    public static string Inspect(string path, IEnumerable<string> members)
    {
        return """
import json as _gh_json
def _gh_plain(value, depth=0):
    if value is None or isinstance(value, (bool, int, float, str)):
        return value
    if depth < 3 and not isinstance(value, (bytes, bytearray)):
        try:
            if hasattr(value, 'keys'):
                return {str(k): _gh_plain(value[k], depth + 1) for k in list(value.keys())[:200]}
        except Exception:
            pass
        try:
            items = list(value)
            if len(items) <= 500:
                return [_gh_plain(v, depth + 1) for v in items]
        except Exception:
            pass
    try:
        return repr(value)
    except Exception:
        return str(type(value).__name__)
def _gh_inspect(path, members):
    target = eval(path)
    result = {'path': path, 'type': type(target).__name__, 'members': {}, 'errors': {}, 'values': {}}
    for member in members:
        try:
            result['members'][member] = _gh_plain(getattr(target, member))
        except Exception as error:
            result['errors'][member] = str(error).splitlines()[0][:300]
    if hasattr(target, 'get_value_names'):
        try:
            for name in list(target.get_value_names()):
                try:
                    result['values'][str(name)] = _gh_plain(target.get_value(name))
                except Exception as error:
                    result['errors'][str(name)] = str(error).splitlines()[0][:300]
        except Exception:
            pass
    return result
print(_gh_json.dumps(_gh_inspect(
""" + PythonLiteral.String(path) + ", " + PythonLiteral.StringList(members) + "), default=str))\n";
    }
}
